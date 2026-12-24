# 边狱巴士外观模组 · Limbus Company Skin Mods

*Limbus Company*（**BepInEx 6**）纯本地角色外观、演出、界面与语音替换 Mod 合集。

> **联合创作｜Only.My.Railgun × Gemini × ChatGPT**  
> - 主创与美术指导：`Only.My.Railgun`  
> - AI 联合开发：`Gemini（Antigravity）`、`ChatGPT（Codex）`  
>
> **版权声明**：本仓库所有 Mod 均为**免费分享**作品，严禁任何形式的倒卖、付费搬运、商用或二次打包收费；转载请注明出处与联合署名（Only.My.Railgun × Gemini × ChatGPT）。  
> **安全性**：纯本地外观/演出/语音替换，**不修改任何战斗数值、技能机制或联机数据**。

## 项目主页与版本更新
- 项目主页：https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods
- 最新版本下载：https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases
- 问题反馈与建议：https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/issues

## [v2.28.1 过场修复 · 预发布](https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases/tag/CertainSinclair-v2.28.1)

「真-真镇终斩」或「醉睡浪浪·星」借用 9-43 过场后，部分关卡的敌方转阶段可能错播学徒与大师。现在优先保留关卡已选的过场，遇到占用时改用普通战斗演出。技能结束、打断和启动失败时会清理自己临时选中的场景。仅更新 `CoinShowcase.dll`，其余 6 个插件及资源不变。

**兼容性提醒**　仅供能正常加载 BepInEx 的环境测试。12 月 24 日游戏更新后，本机隔离启动未生成 BepInEx 日志，尚未完成应龙实战复测。本次未更换加载器。

- 在 [预发布附件](https://github.com/Only-My-Railgun681/Limbus-Company-Skin-Mods/releases/tag/CertainSinclair-v2.28.1) 下载 `CertainSinclair_BepInEx_v2.28.1.zip`（90,683,482 字节，355 个文件），解压后为 `某个辛克莱_BepInEx_v2.28.1`。
- SHA-256 为 `FDC65C758572202822631C1008426EF0E5B1544CD08C6193BDAB8D0FC0272A03`。
- 用 LMM 安装的玩家请退出游戏，用新 ZIP 原位更新并部署。用脚本安装的玩家请先用**旧包**的 `卸载.cmd` 卸载，再用新包安装。不要直接覆盖 DLL，旧版卸载程序会校验文件。旧版校验失败时请保留备份，停止操作。

## 模组列表

| 目录 | 模组名称 | 替换目标 | 当前版本 | 发行版下载 |
| --- | --- | --- | --- | --- |
| [`CertainSinclair-11018/`](./CertainSinclair-11018/) | 某个辛克莱（Certain Sinclair） | 醉手辛克莱（ID `11018`） | `v2.28` | [Release `CertainSinclair-v2.28`](../../releases/tag/CertainSinclair-v2.28) |

## 下载与校验
> **重要提醒**：请**不要**点击右上角绿色 `Code → Download ZIP`（那是源码仓库，不含运行资源无法直接安装）！请前往右侧 **[Releases](../../releases/tag/CertainSinclair-v2.28)** 下载完整整合包 `CertainSinclair_BepInEx_v2.28.zip`。
- 请前往右侧 **Releases** 下载对应模组的完整整合包（ZIP 内已自带前置 BepInEx 6 加载器、插件 DLL、缓存与语音资源）。
- 本仓库仅收录说明文档、安装脚本、校验清单及已脱敏源码（已剥离开发机本地路径）。

### 某个辛克莱 · `v2.28`
- 发行版附件：`CertainSinclair_BepInEx_v2.28.zip`（`90,753,730` 字节，约 `86.5` MB，354 文件，解压后目录名为 `某个辛克莱_BepInEx_v2.28`）
- SHA256：`88C0DA71777CC73704DD6E9F4CC1AD6E6A0DEEB286183D391A02A655E24B8C7C`
