# 代码结构与边界

## 目录地图

```text
apps/
  uni-user-H5/             HBuilderX uni-app Vue 3 JavaScript 用户端（唯一 H5 应用）
  admin-web/               官方 Vben Admin 5 工作区（TypeScript，独立 pnpm 工作区）
packages/
  api-client-js/           H5 使用的 JavaScript API 客户端
services/api/
  src/QuanYouLiao.Api/     ASP.NET Core 10 模块化单体
  tests/                   API 单元/集成测试
database/                  MySQL 初始化脚本
docs/                      项目交接、设计资产和 QA 截图
docs/requirements/         原始需求说明和功能表
tools/design/              设计效果图生成脚本
```

## 边界规则

- `apps/uni-user-H5` 是 HBuilderX 标准工程，源码直接位于工程根目录，只允许 JavaScript 和 Vue SFC：禁止新增 `.ts`、`.tsx`、`lang="ts"` 和 TypeScript 构建配置。
- `apps/admin-web` 是官方 Vben Admin 5 的完整工作区，保留其 TypeScript、路由、权限、表格、表单和多标签页能力。不要把它加入根目录 workspace，也不要删除 `.git-source`。
- `services/api` 是单进程模块化单体。模块入口位于 `Modules/*/*Endpoints.cs`，跨模块共享实体和基础设施需先评估边界，不要把业务逻辑堆进 `Program.cs`。
- 金额统一使用 `decimal(18,2)`，时间统一使用 UTC；支付流水号和回调流水号必须唯一。
- 数据访问统一经过 EF Core `AppDbContext`；开发环境可用 InMemory，联调/验收必须使用 MySQL 8.4。

## 启动入口

- 根目录 `package.json`：H5、管理端、API 的统一快捷脚本。
- `services/api/QuanYouLiao.slnx`：API 和测试解决方案。
- `apps/admin-web/package.json`：官方后台工作区的原生命令。
- `apps/uni-user-H5/package.json`：uni-app H5 命令行构建和 lint；也可用 HBuilderX 直接打开该目录运行。

## 后端模块

`Identity` 负责用户/管理员认证和令牌；`Content` 负责彩种、文章、专辑和权益；`Commerce` 负责订单、支付和钱包；`Promotion` 负责推广、佣金和提现；`Operations` 负责公告、Banner、FAQ、客服；`Admin` 负责管理端资源接口和权限入口。

## 变更原则

1. 新增 API 先在对应模块实现并补测试，再接入 `packages/api-client-js` 或后台 API bridge。
2. H5 页面优先复用 `src/services`、Pinia store 和主题变量，不在页面内复制请求、金额格式化和鉴权逻辑。
3. 后台业务页当前复用 `resource-list.vue`，当某模块需要复杂表单或富文本时再拆成独立视图，避免继续扩大通用页面的条件分支。
4. 设计截图和临时素材放在 `docs/design` 或 `docs/qa`，不要再写入根目录。
