# 运行依赖与版本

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
