# 《光的回响》早期 2D 网页版

这里收录了最早的网页三章、森林动态原型和手势实验，以及改用 Unity 之前的完整网页游戏。页面、脚本和素材保留历史版本的内容。

## 玩完整网页游戏

安装 Python 3 后，在解压出的目录运行下方命令。用 Chrome 或 Edge 打开终端显示的地址，按画面提示开启摄像头和麦克风。

```sh
python server.py --open
```

游戏入口为 [dist/index.html](dist/index.html)。庭院、森林、遗迹和星海由同一个网页衔接。操作、双屏投影和展台硬件见[当时的网页版说明](WEB-README-2026-11-24.md)。

## 直接打开最早的离线章节

解压后，用桌面浏览器直接打开这些 HTML。三章动画的画面、样式和脚本已内嵌。

| 作品 | 文件 |
| --- | --- |
| 第一章 · 森林 | [chapter1-offline.html](original/chapter1-offline.html) |
| 第二章 · 遗迹 | [chapter2-offline.html](original/chapter2-offline.html) |
| 第三章 · 星海 | [chapter3-offline.html](original/chapter3-offline.html) |
| 森林分层动态研究 | [index.html](original/index.html) |
| 手势共鸣实验 | [gesture-lab-standalone.html](original/gesture-lab-standalone.html) |

手势实验可以先用页面的模拟效果按钮。开启真实摄像头识别需加载原版的在线 MediaPipe 模型。

## 源码与素材

- [original/](original/) 收录 2026 年 10 月的早期网页、Canvas 脚本、图片图层、场景笔记、手势和物理反馈测试、Arduino 固件。
- [dist/](dist/) 和配套脚本来自 [Unity 改版前的网页版提交](https://github.com/huanzro/creative-coding/commit/e7a8f4a)，包含完整网页游戏、共享素材和本地识别资源。
- [hardware/](hardware/) 和 [docs/](docs/) 包含整合网页游戏的展台固件和接线资料。[素材与依赖来源](THIRD_PARTY.md)。
