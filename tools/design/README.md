# 设计工具

`render_red_gold_concepts.py` 用于生成方案 C 的红金视觉概念图。脚本依赖 Pillow 和 Windows 中文字体，从仓库任意目录执行均可：

```powershell
python tools/design/render_red_gold_concepts.py
```

输出写入 `docs/design/concepts`，不会再在根目录创建临时 `output` 文件夹。

`crop_fortune_icons.py` 会把生成的 4×4 图集去底色并裁切成 `apps/uni-user-H5/static/fortune/icons` 下的 128×128 WebP 图标。
