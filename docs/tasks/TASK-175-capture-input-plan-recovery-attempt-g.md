# TASK-175：真实采样 input-plan 路径局部修复与 attempt-g

日期：2026-10-27。状态：input-plan实际路径修复及限定只读复核完成，路径修复PASS。真实运行准入仍待用户决定：g入口以部署校验替换原20项当前控制门槛，限定卡未授权取消该门槛；本卡“不重跑、不继承”与保留原门槛的接线要求未写完整。未授权真实采样，不自动派修。

## 已确认阻断

attempt-f 唯一真实运行在 ready 阶段失败：Host 从 `TASK173_ROOT/input-plan.json` 读取计划，但实际 `TASK173_ROOT` 指向 attempt-f，文件只存在于 attempt-c。Provider 预热、16次测量、WPR start、ETL 和 decode 均未执行。attempt-f 失败证据保持封存。

## 唯一修复

新根：`.codex-artifacts/task175-generated-provider-oncpu-attribution/attempt-g/`；新准备 RunId：`task175-preparation-g`；新运行 RunId：`task175-provider-g`；新 nonce、instance 和 runtime 输出目录。

仅在 g 的 authoring 阶段复制 attempt-c 已验证的 `input-plan.json` 到 g 根，并记录来源路径、bytes、SHA-256 与目标路径、bytes、SHA-256。生成的 launch、冻结清单、Host 启动参数和启动前校验必须全部引用 g 根的这份文件；Host 实际访问路径与入口校验路径必须相同。禁止把 `TASK173_ROOT` 改回 attempt-c，禁止向已封存 attempt-f 补文件，禁止复用 f 的 runtime 输出目录。

Host、Reader、WPR profile、输入内容、binary identity 和 Provider 逻辑保持 attempt-f 冻结值；仅运行身份、输出根和 input-plan 的实际路径随 g 更新。修复不得修改 Host 源码或生产 Provider。

## 预算与固定范围

保留 attempt-f 失败及其运行消耗。新准备只做 input-plan 部署、hash/路径绑定和启动前只读校验；不重跑20项控制、43项套件、12次语义或构建。首个必要失败即停，不修改 hash、不重试、不在同一 RunId 继续。

真实运行仍需用户单独批准：单次管理员入口、单命名 WPR、预热1次、窗口内16次 Provider 调用、一次 decode；总预算≤600秒，30秒内请求 stop，stop独立≤120秒，失败不重试。g 准备通过不代表真实采样已授权。

## 证据要求

准备 receipt 必须明确：`input_plan_path` 为 g 根实际路径、`input_plan_sha256` 与冻结文件匹配、`historical_reference_used=false`、attempt-f 不作为当前准入来源。启动前校验必须在任何 Host/WPR start 前执行，并拒绝缺失、路径漂移、hash漂移或输出目录已存在。

稳定交付后由原只读 Verifier 仅复核 input-plan 路径修复、绑定、保护和首失败边界。通过后再申请一次新的真实管理员运行授权；不自动沿用 attempt-f 的运行授权。

## 实际结果与未决项

g实际计划文件为197 bytes，SHA-256 `e50d4a94457df0a12b3dc5783f9d04286fb9bdd78000d2a04f5d2e6fea03392a`，Host/校验均访问g根同一路径，缺失/路径/hash漂移及已有runtime会被拒绝。唯一部署准备校验内部0.1955129秒、外层0.6393201秒；真实Host/Provider/WPR/Reader/管理员入口/20项控制/其他套件均0。

stable-seal SHA-256 `7c8f4c988baf4141e98593ca43c91345b23c086a3fa231d9da92325f788f8d30`；原只读Verifier确认24项seal、15项冻结、60项launch绑定、100条保护记录一致且输出闭合。详见attempt-g/verifier-review.md。

本轮仅证明F175-CAPTURE-F-1路径修复；不能据READY_WITH_INPUT_PLAN_BINDING声明原20项运行门槛仍被执行。未决finding须由用户决定，不能以当前部署PASS自动准入真实采样或追加检查。历史文件及原结果保持不变。
