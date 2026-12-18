import AppKit

// Original launcher artwork. The small and Retina sizes share the same grid.
func makeIcon(_ side:Int, _ url:URL) throws {
    let s=CGFloat(side)
    let rep=NSBitmapImageRep(bitmapDataPlanes:nil,pixelsWide:side,pixelsHigh:side,
        bitsPerSample:8,samplesPerPixel:4,hasAlpha:true,isPlanar:false,colorSpaceName:.deviceRGB,
        bytesPerRow:0,bitsPerPixel:0)!
    rep.size=NSSize(width:s,height:s)
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current=NSGraphicsContext(bitmapImageRep:rep)!
    let cx=NSGraphicsContext.current!.cgContext
    cx.scaleBy(x:s/64,y:s/64)
    func color(_ rgb:Int)->NSColor {
        NSColor(srgbRed:CGFloat(rgb>>16)/255,green:CGFloat((rgb>>8)&255)/255,blue:CGFloat(rgb&255)/255,alpha:1)
    }
    let base=NSBezierPath(roundedRect:NSRect(x:4,y:4,width:56,height:56),xRadius:13,yRadius:13)
    NSGraphicsContext.saveGraphicsState()
    let shadow=NSShadow()
    shadow.shadowColor=NSColor.black.withAlphaComponent(0.24)
    shadow.shadowOffset=NSSize(width:0,height:-1.4)
    shadow.shadowBlurRadius=2
    shadow.set()
    color(0x9547bb).setFill()
    base.fill()
    NSGraphicsContext.restoreGraphicsState()
    // Interpolate one horizontal scanline at a time to avoid noisy gradient
    // dithering in the high-resolution icon representations.
    cx.saveGState()
    base.addClip()
    cx.setShouldAntialias(false)
    let ramp=NSGradient(colors:[color(0x7551cf),color(0xb693fc),color(0xffc5ef)])!
    for row in 0..<side {
        cx.setFillColor(ramp.interpolatedColor(atLocation:CGFloat(row)/s).cgColor)
        cx.fill(CGRect(x:0,y:CGFloat(row)*64/s,width:64,height:64/s))
    }
    cx.restoreGState()
    cx.setShouldAntialias(false)
    func rect(_ x:Int,_ y:Int,_ w:Int,_ h:Int,_ rgb:Int){
        cx.setFillColor(color(rgb).cgColor)
        cx.fill(CGRect(x:x,y:y,width:w,height:h))
    }
    let edge=0x392453
    rect(13,18,38,30,edge)
    rect(15,16,34,34,edge)
    rect(15,19,34,29,0xfff1fe)
    rect(16,18,32,3,0xdac0f3)
    rect(18,23,28,22,edge)
    rect(20,25,24,18,0x443368)
    rect(20,41,24,2,0x59487d)
    rect(41,19,4,2,0x43ceaf)
    rect(26,13,12,4,edge)
    rect(28,14,8,2,0xf7d5fc)
    rect(21,10,22,4,edge)
    rect(23,12,18,1,0xffe1ff)
    let heart=[".##..##.","########","########","########",".######.","..####..","...##..."]
    for (j,row) in heart.enumerated() {
        for (i,pix) in row.enumerated() where pix=="#" {
            rect(24+i*2,39-j*2,2,2,j>4 ? 0xf967b6 : 0xff92ca)
        }
    }
    rect(26,37,2,2,0xfff5ff)
    rect(28,39,2,2,0xffdeed)
    for (x,y) in [(51,48),(13,19),(44,53)] {
        rect(x-1,y-3,2,7,0xfffcda)
        rect(x-3,y-1,6,3,0xfffcda)
    }
    NSGraphicsContext.restoreGraphicsState()
    try rep.representation(using:.png,properties:[:])!.write(to:url)
}
let output=URL(fileURLWithPath:CommandLine.arguments[1], isDirectory:true)
for n in [16,32,128,256,512] {
    for factor in [1,2] {
        let suffix = factor==2 ? "@2x" : ""
        try makeIcon(n*factor,output.appendingPathComponent("icon_\(n)x\(n)\(suffix).png"))
    }
}
