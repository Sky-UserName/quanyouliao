# 全有料

全有料是一个面向彩票预测内容的多应用单仓库项目：用户端使用 `uni-app + Vue 3 + JavaScript` 编译 H5，管理端基于官方 Vben Admin 5，服务端使用 `ASP.NET Core 10 + EF Core 10 + MySQL 8.4`。

## 先看这里

- [项目进度与待办](docs/PROJECT_STATUS.md)：接手开发前必读，包含完成度、风险、下一步和验收标准。
- [代码结构与边界](docs/ARCHITECTURE.md)：说明每个应用/服务的职责、启动入口和约束。
- [设计资产](docs/design/README.md)：方案 C 效果图、原型图和生成脚本的归档位置。
- [视觉回归记录](docs/qa/README.md)：最近一次 H5/后台冒烟检查和截图。
- [需求基线](docs/requirements/README.md)：原始原型说明和功能表。

## 本地启动

```powershell
pnpm install
dotnet restore services/api/QuanYouLiao.slnx
pnpm run dev:api
pnpm run dev:h5
pnpm run dev:admin
```

默认地址：API `http://localhost:5080`，OpenAPI `http://localhost:5080/openapi/v1.json`，H5 `http://localhost:5173`，管理端 `http://localhost:5666`。

用户端工程位于 `apps/uni-user-H5`，可直接用 HBuilderX 打开该目录运行；命令行开发和构建仍使用根目录的 `pnpm run dev:h5`、`pnpm run build:h5`。

开发环境默认使用 InMemory 数据库和种子数据；切换 MySQL 前请阅读 [项目进度与待办](docs/PROJECT_STATUS.md) 的环境变量和数据库章节。

## 常用验证

```powershell
pnpm run lint:h5
pnpm run build:h5
pnpm run build:admin
dotnet test services/api/QuanYouLiao.slnx
```

用户端禁止新增 `.ts`、`.tsx` 或 `lang="ts"`；Vben Admin 5 保留官方 TypeScript 技术栈。
