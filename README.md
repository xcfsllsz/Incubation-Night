# 潜伏期 · 夜班

**INCUBATION 3.0**　｜　48 小时创作命题「我爱你」　｜　第一人称科幻悬疑游戏

雨下到第七天，你接到一纸调令，前往第七环区传染病医院支援夜班。你是值班医生，工号 0712。早上六点交班前，你要完成三例干预。

凌晨一点四十分，一间停用十一年的病房响起了呼叫铃。

## 开始游戏

Windows x64 版请完整解压 `Incubation-Win64.zip`，双击 `Incubation/Incubation.exe`。保留同级的数据目录和运行库。中文配音与简体中文字幕随游戏提供，游玩无需联网、登录或安装语音模型。

| 操作 | 按键 |
| --- | --- |
| 移动、加速、蹲下 | WASD、左 Shift、C 或左 Ctrl |
| 环顾、近看 | 移动鼠标、按住右键 |
| 调查与操作 | 对准目标按 E 或鼠标左键。出现「按住」时保持到进度条填满 |
| 操作终端 | 用鼠标点选、拖动或长按。比对波形时，上下方向键选轨，左右方向键微调 |
| 略过当前普通对白 | 空格 |
| 夜班随记、暂停 | Tab、Esc |

### 读信与查阅记录

调令、交班簿和来信都从抬头读到落款。按 **E** 或点击纸页下方的提示继续。多页信件可按 **←** 或点「上一页」回读。遇到需要做决定的便笺，请点击纸页下方的选项。纸页会一直停在当前画面，等你翻页。

核对住院登记时，点「前一份」或「后一份」切换登记，点「重读回信」查看线索。选好后再按 **E** 或点「取出这份登记」。

按 **Tab** 打开「夜班随记」，默认翻到最新一页。点「翻到信件」可重读已收好的信件副本，用 **← / →** 翻页。副本只供阅读，重读不会重新签字、操作设备或改变选择。点「回到随记」返回笔记，再按 **Tab** 合上。

### 存档与设置

3.0 版进度与旧版分开保存。首次进入新版请选「开始游戏」。每章开头和第七章中途各有自动存档。「继续」从最近的存档点恢复。「本章重来」和「重访章节」从对应章节开头进入，也会更新续玩位置。

设置可调总音量、配音音量、转身灵敏度、字幕大小、方位提示、镜头晃动和全屏显示。

游戏包含暗场、红光巡检、追逐、警报声、突然静音及涉及丧失的情节。疾病、机构与干预流程均为虚构。

## Unity 工程

解压 `Incubation-Unity6.zip`，在 Unity Hub 添加包含 `Assets`、`Packages` 和 `ProjectSettings` 的 `Incubation` 目录。项目使用 Unity **6000.7.1f1**、URP **17.7.0** 和 Input System。首次导入可能需要下载 Unity 包。

1. 打开 `Assets/Scenes/Overture.unity` 并播放。医院、连廊、住宅、运送层与档案库会在运行时按章节加载和布置。
2. 制作 Windows 版时，安装对应编辑器的 Windows 构建支持，选择菜单 `Incubation/Windows x64`。程序输出到 `Build/Incubation/`。
3. 如需重建场景入口，菜单 `Incubation/Prepare scenes` 会重写六个场景、导演预制体和构建列表。已有手工修改请先保存副本。

| 位置 | 内容 |
| --- | --- |
| `Assets/Runtime/RainGame.cs`、`NightShift.cs`、`Recall.cs` | 章节、进度、交互流程和演出 |
| `Assets/Runtime/Pages.cs`、`Correspondence.cs`、`Annals.cs` | 纸页、信件、住院登记、夜班随记与历史档案 |
| `Assets/Runtime/Review.cs`、`Custody.cs` | 职工检测、病案封面、调阅申请与尾声演出 |
| `Assets/Runtime/Clinical.cs`、`WorkDesk.cs` | 波形比对、配电、历史样本、干预与拼图 |
| `Assets/Runtime/Ward.cs`、`Ring.cs`、`Vault.cs`、`House.cs` | 隔离病区、环城连廊、地下档案库与原住所 |
| `Assets/Runtime/Transit.cs`、`Pursuit.cs` | 运送层、巡检与重试点 |
| `Workshop/night.txt`、`Assets/Resources/Cues.json` | 含结局的对白原稿与运行时字幕 |
| `Workshop/Performance.json` | 按演出顺序排列的配音表。章节以 `chapter` 字段为准，台词沿用原编号 |
| `Assets/Resources/Dialogue/`、`Notices/Dialogue.tsv` | 按对白编号存放的 151 条中文配音与校验表 |

## 发行检查

在工程根目录用 Python 3.11 或更新版本运行。下列两条命令只检查文件，不生成压缩包。

```powershell
python Workshop/package.py project --check
python Workshop/package.py win --check
```

第二条需要已有本次 Windows 构建。去掉 `--check` 可分别生成工程包和 Windows 包。直接执行 `python Workshop/package.py` 会生成两者。压缩包及同名 `.sha256` 校验文件位于 `Release/`。资源或脚本有变更时，先重新构建播放器。

打包脚本按清单收录工程和制作工具，核对字幕、演出表、配音文件及其 SHA-256。正式包要求所有录音齐全。录音未齐时可为内部测试追加 `--allow-pending`，输出文件名会加上 `-Preview`，包内说明会列出待录数量。原始录音、语音模型、开发环境、缓存和运行截图不随包分发。

### 制作与验证工具

- `Workshop/Run-Windows.ps1 -Route main` 和 `Workshop/Run-Windows.ps1 -Route alternate` 启动本地 Windows 构建，分别测试正常操作及误操作后的恢复流程。脚本把运行记录写入 `Proof/`，并调用 `verify_run.py` 核对。文件检查不能代替实际游玩。
- 装有 Pillow 时，演练后可运行 `python Workshop/verify_paper.py main alternate`。脚本会检查截图里的纸张和字迹，比较翻页、回读前后的画面，核对签署与查档顺序。并排版本请用 `python Workshop/verify_paper.py Night-3.0/main Night-3.0/alternate`。
- `python Workshop/voice_release.py --require-all` 读取成品 WAV 和校验表，生成配音压缩包和离线试听页。无需重新合成语音。
- `Workshop/master.py` 用 NumPy 与 SciPy 处理录音，`Workshop/crayon.py` 用 Pillow 与 NumPy 生成蜡笔画和六张纸片。工程已包含成品资源，正常运行无需执行这些脚本。

## 制作与来源

《潜伏期》创作组负责故事与概念设计，Codex 协作完成美术、程序和演出。角色、终端、档案录音和开场广播使用本地 Qwen3-TTS-12Hz-1.7B-VoiceDesign 合成的虚构声线。环境广播另有 OpenAI Sound 生成的素材。

音效录音、改编与署名见 [来源说明](Notices/来源说明.txt)、[素材清单](Notices/Inventory.tsv) 和 [环境实录](Notices/环境实录.txt)。Noto Sans SC 与 Noto Serif SC 的字体许可原文随工程和游戏保留在 `Notices/`。

## 发行版复测

在本机工程根目录运行以下命令。每次演练会启动实际打包后的游戏，检查通关事件、交互画面和语音资源。最后两条命令会通过 Unity 内部音轨检查黑屏处的停顿，不读取麦克风。

```powershell
./Workshop/Run-Windows.ps1 -Route main -Graphics d3d12
./Workshop/Run-Windows.ps1 -Route alternate -Graphics d3d11
./Workshop/Run-Windows.ps1 -Route main -SoundCheck
./Workshop/Run-Windows.ps1 -Route alternate -SoundCheck
```

主线音轨检查还会单独导出一段游戏内对话，写入 `Proof/mix-main/Proof/Archive.wav`。要在旧版仍运行时并排测试，可在 Unity 批处理调用 `Edition.Windows` 时加入 `-parallelPlayer`。随后对打包脚本使用 `--parallel-player`，对演练脚本使用 `-ParallelPlayer`。并排版本单独写入 `Build/Night-3.0/` 和 `Proof/Night-3.0/`。

## 章节与操作提示

<details>
<summary>展开查看完整流程与结局（含剧透）</summary>

游戏有一个结局。常规演练（`main`）会把录音机留作复检，尾声里能多听一小段录音。另一轮演练（`alternate`）会交回录音机，故意试错、回读信件、在追捕中重试，并撤回查档申请后重新签署。

| 章节 | 值班事项 |
| --- | --- |
| 第一章　夜班调令 | 在连廊领取调令。完成入院问询和检测后，到护士站取钥匙，记下交班簿里的响铃时间。 |
| 第二章　两段录音 | 把录音机拨到响铃的那一分钟。拖动橙色波形对齐青色标尺，找出两段录音的共同刺激源。完成 003 的干预后，用原带复检。 |
| 第三章　旧住院部 | 看到「停步」就松开移动键，等「通行」再走。在配电柜上切换导线，按编号核对来线和铭牌。对照学校的回信，核对登记里的汇款笔数和印章，再完成 009 的干预。 |
| 第四章　第七个孩子 | 处理回收柜里的录音机，接通 017 的对讲机。对照调令和监护记录，补齐编号。 |
| 第五章　墙的另一边 | 回访原住所，读到信封背面，沿撕痕拼回六张纸片。记住蜡笔星星离门框的距离，到墙的另一边核对。 |
| 第六章　第三例干预 | 回到医院，按住执行键完成 017 的干预。和她说话，再敲两下。医生的腕带转为阳性后，赶到走廊尽头，扳下货梯的紧急开关。 |
| 第七章　封锁 | 按住左 Shift 跑到黄黑闸门，扳动左侧手柄。走进巡检区后，站在运送车背后，看到「已遮挡」再等红光熄灭。趁换位跑向下一辆车，最后拉开右侧检修闸。被定位会退回当前路段。 |
| 第七章　档案库 | 脱离追捕时会自动存档。读值班台的便笺，听两侧柜架上的录音，到读卡器复原纸签。找出同一台机器上一月四日初诊、四月四日复诊的记录。到档案台听完告知，按住 E 或签署区确认调阅。若撤回，可先在读卡器复查索引，再向档案台申请。 |
| 第七章　旧病历 | 读完 2031 年的医生来信，放映两次问诊。沿拨款记录查找立法文件，用现行标准复测当年的样本。读到封底后回放自己的入院问询，再把画翻过来。 |
| 尾声　最后的复检 | 呼叫 017 号病房。收容机根据查档记录找到医生，防疫署接管终端，强制执行第四例干预。出现提示时按 E 复述，再接通下一位患者。留意医生在干预前后两次说出的同一句话，以及复岗时响起的两下敲门声。 |

</details>
