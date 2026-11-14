# 宣传片与 itch.io 素材工具

宣传片的每个镜头都是真实游戏画面：录制器用虚拟鼠标真的去拖乘客、移 7 号牌、按发车。音乐是游戏自己的背景音乐，音效也是游戏自己的，按游戏里播放的那一帧放回去。成品和文案都在 `Builds/Itch/`（已被 git 忽略）。

| 文件 | 用途 |
|---|---|
| `TrailerDirector.cs.txt` | 录制器。后缀是 `.txt`，所以不会被 Unity 编译 |
| `make_trailer.py` | 剪宣传片。分镜和字幕写在 `script()` 里，16:9 和竖版用同一份 |
| `make_stills.py` | 从 16:9 素材导出 itch.io 封面和截图 |
| `text.py` | 用游戏自带的 Noto Sans SC 排字（Windows GDI，不需要 Pillow） |
| `png.py` | 写 PNG |
| `mf_encoder.py` | 用 Windows 自带的 Media Foundation 编码 H.264 + AAC，不需要 ffmpeg |

只需要 Python 3、numpy 和 scipy。

## 重录素材

录制不碰开着的 Unity 工程，要在一份隔离副本里跑。

1. 把 `Assets`、`Packages`、`ProjectSettings` 复制到临时文件夹。
2. 在副本里改两处：
   - `Assets/Scripts/Game/Sfx.cs`：在 `Play` 方法前加 `public static event Action<AudioClip, float, float> Played;`，并在 `Play` 的 `if (clip == null) return;` 之后加 `Played?.Invoke(clip, volume, pitch);`。录制器靠它记录每个音效在哪一帧响。
   - `Assets/Scripts/Game/UI/Ui.cs`：`Follow.LateUpdate` 里的 `Screen.width` 换成 `view.pixelWidth`，这样画到 RenderTexture 时弹字的位置才对。
3. 把 `TrailerDirector.cs.txt` 复制成副本里的 `Assets/Scripts/Trailer/TrailerDirector.cs`。
4. 在副本里打一个 Windows 版（Mono 即可），比如用一个 `BuildPipeline.BuildPlayer` 的编辑器脚本，以 `-batchmode -buildTarget StandaloneWindows64 -executeMethod` 运行。
5. 分别录横版和竖版：

```bash
SeatNo7.exe -batchmode -trailer -out <横版素材文件夹> -w 1920 -h 1080
```

```bash
SeatNo7.exe -batchmode -trailer -out <竖版素材文件夹> -w 1080 -h 1920
```

加 `-check` 只每 2 秒存一张 PNG，用来检查构图；加 `-takes title,plan` 只录指定的镜头。画面以 2 倍分辨率渲染再缩小，边缘更干净。每个版本约 20 GB 原始帧。

**素材是怎么拍的。** 录制时只显示从场景里弹出的字和事件横幅，隐藏面板、按钮、名牌和提示框，游戏语言设为英文。镜头机位由录制器控制，不是游戏里的视角。第 6 站故意把高个子放在 7 号座位的吊灯下面，拍幸运躲过吊灯的那一下，那一站本身并没有解开。

## 重剪宣传片

```bash
python -I -X utf8 Tools/Trailer/make_trailer.py <横版素材文件夹> Builds/Itch/SeatNo7-trailer-16x9.mp4
```

```bash
python -I -X utf8 Tools/Trailer/make_trailer.py <竖版素材文件夹> Builds/Itch/SeatNo7-trailer-vertical.mp4
```

加 `--still` 输出每个镜头的一张定格图，不渲染视频；加 `--audio` 只输出音轨。

剪辑按音乐的小节切（92 BPM，每小节约 2.6 秒）。开场只有电钢琴、贝斯和陶笛那一层，发车后加入刷子鼓和八音盒那一层，片尾再收掉，和游戏里一样。

## 封面和截图

```bash
python -I -X utf8 Tools/Trailer/make_stills.py <横版素材文件夹> Builds/Itch
```
