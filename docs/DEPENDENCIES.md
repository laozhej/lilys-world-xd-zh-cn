# 运行依赖与版本

## 1.1.0 中文显示字体

插件目录中新增三个改名子集，与 `Font-Licenses.txt` 一起安装。每个字体都从上游原始 TTF 提取补丁用字并修改字体名称。没有改动游戏里的西文字体文件。使用 [SIL Open Font License 1.1](https://openfontlicense.org/) 的字体及上游组件说明随附保留。子集和原件摘要可在维护包 `faces/subsets.json` 中核对。

| 补丁文件 | 来源 | 主要用途 |
|---|---|---|
| LilyCN-Pixel.ttf | [缝合像素字体 2026.11.10](https://github.com/TakWolf/fusion-pixel-font/releases/tag/2026.11.10) 的 12px 比例版简体中文 TTF | 桌面、菜单按钮、部分窗口及小游戏 |
| LilyCN-Ink.ttf | [霞鹜文楷 Medium 1.530](https://github.com/lxgw/LxgwWenKai/releases/tag/v1.530) | 手写博客、心情、个人网页 |
| LilyCN-Pop.ttf | [站酷快乐体 Regular](https://github.com/google/fonts/tree/main/ofl/zcoolkuaile) | 趣味标题、星座页面等 |

字体许可文本分别来自缝合像素字体的官方压缩包、[文楷 OFL](https://github.com/lxgw/LxgwWenKai/blob/v1.530/OFL.txt) 和 [快乐体 OFL](https://github.com/google/fonts/blob/main/ofl/zcoolkuaile/OFL.txt)。缝合像素字体上游另含 Ark Pixel、Cubic 11 和 Galmuri 的声明，随包保留。游戏自带的 Noto 字体只在内存中使用。

## 加载器与游戏依赖

本次实测使用 [BepInEx 5.4.23.6 官方发行版](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)，按 [BepInEx 安装说明](https://docs.bepinex.dev/articles/user_guide/installation/index.html) 选择 Windows x64。运行包内保留官方压缩包，未重编其 DLL。安装器忽略根目录的 changelog.txt，避免与游戏同名文件冲突。

| 文件 | SHA-256 |
|---|---|
| BepInEx_win_x64_5.4.23.6.zip | `6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755` |
| lily's world XD.exe | `8FFABC052B5927237F99E51917335C614CCC4380CA6F7495907DBAD1989D1941` |
| Assembly-CSharp.dll | `D38DA087E123EC5F636F12F1F8B5039828C7D0386DAB69ECAC72E6BA5DA19657` |

- BepInEx 的 [MIT 许可](https://github.com/BepInEx/BepInEx/blob/v5.4.23.6/LICENSE) 见 `BepInEx-LICENSE.txt`。使用发行包自带的 HarmonyX、Mono.Cecil、MonoMod 和 UnityDoorstop。第三方组件见各自的上游仓库与许可，包括 [HarmonyX](https://github.com/BepInEx/HarmonyX)、[Mono.Cecil](https://github.com/jbevain/cecil)、[MonoMod](https://github.com/MonoMod/MonoMod) 和 [UnityDoorstop](https://github.com/NeighTools/UnityDoorstop)。
- Noto Sans SC 沿用游戏资源。补丁启动时在内存中建立 TMP Dynamic 多图集。字体本体不随补丁分发。[Noto Sans SC 的 SIL Open Font License 1.1](https://github.com/google/fonts/blob/main/ofl/notosanssc/OFL.txt) 见 `NotoSansSC-OFL.txt`。
- 运行包的许可文件在 `licenses` 目录。维护包放在 `docs`。Unity、TextMeshPro、Yarn Spinner、Newtonsoft.Json、I2 及游戏专用类均引用本机游戏文件。
- 运行插件本身不连接在线翻译服务，不调用 Steam 账号接口，不读取摄像头，不记录玩家输入。原游戏的直播设置仍由游戏控制。
