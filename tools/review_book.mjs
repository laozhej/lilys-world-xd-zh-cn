import fs from 'node:fs/promises';
import {SpreadsheetFile,Workbook} from '@oai/artifact-tool';

// Run from the root after tools/review.py. Keep each translation and its
// reviewer fields together in the filterable table, even when sorted.
const data=JSON.parse(await fs.readFile('out/review.json','utf8'));
const folder='outputs/lilycn-1.2.0';
await fs.mkdir(folder,{recursive:true});
const w=Workbook.create(),s=w.worksheets.add('英中对照');
const get=a=>s.getRange(a);
const clean=s=>s.replace(/<\/?(?:b|i|s|u|align|size|color|font|link|mark|line-height|cspace|voffset|alpha|indent|nobr)(?:=[^<>]*)?>|\[\/?color(?:=[^\]]*)?\]|\*\*/gi,'').replace(/\u200b/g,'〔零宽空格〕').replace(/\r\n?|\n/g,'\n').replace(/\t/g,'    ');
const widths=[156,395,371,150,100,125,118,105,228,248,126];
const heads=['编号','英文原文或词条键','中文译文','建议译法或备注','校对状态','来源','文本类型','本版变动','使用位置','校对提示','文件'];
const matrix=[],heights=[],segments=[];
function length(text){
 let total=0;
 for(const c of text)total+=c.charCodeAt(0)>255?14.9:/[W@%#Mw]/.test(c)?11.6:/[iIfjl t.,:'"()!]/.test(c)?4.8:8.3;
 return total;
}
const lines=(v,col)=>String(v??'').split('\n').map(x=>Math.max(1,Math.ceil(length(x)/(widths[col]-17)))).reduce((a,b)=>a+b,0);
function splitPair(en,zh){
 // Stay below Excel's 409-point row limit. Prefer matching source paragraphs
 // over fixed length chunks; split single very long paragraphs only if needed.
 if(Math.max(lines(en,1),lines(zh,2))<=21)return [[en,zh]];
 const a=en.split('\n'),b=zh.split('\n');
 if(a.length===b.length && a.length>1){
  const pieces=[];let start=0;
  for(let i=0;i<a.length;i++){
   if(i>start && Math.max(lines(a.slice(start,i+1).join('\n'),1),lines(b.slice(start,i+1).join('\n'),2))>17){
    pieces.push(...splitPair(a.slice(start,i).join('\n'),b.slice(start,i).join('\n')));start=i;
   }
  }
  pieces.push(...splitPair(a.slice(start).join('\n'),b.slice(start).join('\n')));
  return pieces;
 }
 const n=Math.ceil(Math.max(lines(en,1),lines(zh,2))/15);
 function pieces(x){
  const slices=[];let k=0;
  for(let i=1;i<n;i++){
    const end=Math.floor(x.length*i/n);
    const bound=Math.floor(x.length/(n*5));
    const tail=x.slice(end,end+bound).search(/[。！？.?!\n]/);
    const next=tail>=0?end+tail+1:end;
    slices.push(x.slice(k,next));k=next;
  }
  slices.push(x.slice(k));return slices;
 }
 const lhs=pieces(en),rhs=pieces(zh);
 return lhs.map((part,i)=>[part,rhs[i]]);
}
for(const r of data){
 const en=clean(r.en),zh=clean(r.zh),pairs=splitPair(en,zh);
 const last=matrix.length;
 for(let i=0;i<pairs.length;i++){
  const part=pairs.length>1?' ['+(i+1)+'/'+pairs.length+']':'';
  const v=[r.id+part,pairs[i][0],pairs[i][1],null,null,r.group,r.mode,r.removed?'删换行 '+r.removed:r.old?'已调整':null,r.location,r.note||null,r.file];
  matrix.push(v.map(a=>typeof a==='string' && a.startsWith('=')?"'"+a:a));
  const high=Math.max(...v.map(lines));
  heights.push(high===1?14:Math.min(400,high*16+4));
 }
 segments.push([r.id,last+7,matrix.length+6]);
}
const end=matrix.length+6;
s.showGridLines=false;
const content=get('B2:L'+end);
content.format.font={name:'Helvetica Neue',size:10,color:'#292540'};
content.format.verticalAlignment='center';
content.format.horizontalAlignment='left';
widths.forEach((width,i)=>{s.getCell(1,1+i).format.columnWidthPx=width});
get('A1').format.columnWidth=2.83203125;
get('B2').values=[["lily's world XD 1.2.0 中文补丁校对表"]];
get('B2:L2').format.borders={bottom:{style:'thin',color:'#A7A1C6'}};
get('B2').format.font={name:'Helvetica Neue',size:14,bold:true,color:'#443774'};
get('B2').format.rowHeight=26;
get('B3').values=[['英中对照']];
get('B3').format.font.color='#6B6381';
get('B5').values=[['含剧情及谜题剧透。可筛选来源和本版变动。长文按编号分段，英文栏为空时显示词条键。原始标签和对象路径见离线对照页。']];
get('B5').format.font.italic=true;
get('B5').format.rowHeight=20;
get('B6:L6').values=[heads];
get('B7:L'+end).setNumberFormat('@');
get('B7:L'+end).values=matrix;
const table=s.tables.add('B6:L'+end,true,'LilyCNReview');
table.showFilterButton=true;table.style='TableStyleLight1';table.showBandedColumns=false;
get('B6:L6').format.fill='#F2F2F2';get('B6:L6').format.font={name:'Helvetica Neue',size:10,color:'#342D50',bold:true};
get('B6:L6').format.horizontalAlignment='center';get('B6:L6').format.rowHeight=14;
get('B7:L'+end).format.wrapText=true;
get('B7:B'+end).format.font.color='#524280';
get('C7:C'+end).format.font.color='#464259';
get('E7:F'+end).format.fill='#FFF5CF';
get('F7:F'+end).dataValidation={rule:{type:'list',values:['待核对','需修改','已核对','保留原文']}};
get('I7:I'+end).format.font.color='#812450';
get('K7:L'+end).format.font.color='#57536A';
for(let n=0;n<heights.length;){
 let j=n+1;while(j<heights.length && heights[j]===heights[n])j++;
 get('B'+(n+7)+':B'+(j+6)).format.rowHeight=heights[n];n=j;
}
s.freezePanes.freezeRows(6);s.freezePanes.freezeColumns(2);
w.recalculate();
console.log((await w.inspect({kind:'region',sheetId:s.name,range:'B6:D10',maxChars:410})).ndjson);
console.log((await w.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#N/A|#NUM!|#NULL!|#SPILL!|#CALC!',options:{useRegex:true,maxResults:10},maxChars:260})).ndjson);
for(const [addr,file] of [['A1:L15','opening'],['A'+segments.find(x=>x[0]==='extra:105')[1]+':F'+segments.find(x=>x[0]==='extra:105')[1],'long']]){
 const pic=await w.render({sheetName:s.name,range:addr,scale:1,format:'png'});
 await fs.writeFile('out/review-'+file+'.png',new Uint8Array(await pic.arrayBuffer()));
}
const out=await SpreadsheetFile.exportXlsx(w);
await out.save(folder+'/LilyCN-1.2.0-英中校对表.xlsx');
await fs.writeFile('out/review-proof.json',JSON.stringify({segments,matrix,heights,heads}));
console.log(data.length,'records',matrix.length,'rows',Math.max(...heights),'pt');
