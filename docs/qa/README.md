# QA 记录

`screenshots/` 保存最近一次本地 Playwright 视觉冒烟截图，便于后续开发比较布局回归。

最近一次结果：

- H5 分类、文章、专辑、订单、钱包和推广接口返回正常，首页渲染 5 条卡片，无 loading/empty 卡死。
- 手机端首页、专辑列表/详情、订单详情、钱包明细、推广中心、提现页、邀请海报和团队页均无横向溢出。
- 推广中心账户信息、功能专区、实时佣金动态和提现入口均已验证；支付宝方式可正确显示账号字段。
- 自动完成一次开发支付，专辑权益发放成功，专辑内付费文章可读取完整正文。
- 文章/专辑支付弹窗均支持右上角关闭和点击遮罩关闭，自动化冒烟已覆盖两种关闭方式。
- 财富主题背景和首页横幅已加载；底部导航 4 个图标均加载成功，文字可见，选中/未选中颜色对比正常。
- `h5-home-mobile-v4.png`、`h5-profile-mobile-v4.png`、`h5-article-detail-mobile-v4.png`、`h5-purchase-notice-mobile-v4.png`、`h5-promotion-mobile-v4.png`、`h5-withdraw-mobile-v4.png`、`h5-album-list-mobile-v3.png`、`h5-album-detail-mobile-v3.png` 和 `h5-order-detail-mobile-v3.png` 是当前移动端基准截图。
- 管理端用户页接口返回 200，页面无溢出。

完整的 H5/管理端 E2E 尚未完成，详见 `../PROJECT_STATUS.md`。
