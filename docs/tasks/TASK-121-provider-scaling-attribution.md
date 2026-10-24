# TASK-121: Provider scaling attribution after identity-only overlap

## Scope

2026-10-19 用户授权一次独立的 bounded synthetic measurement，用于分析
ordinary width 1/2 的 Provider、route、Writer、队列等待和总 wall time。
本任务不访问真实项目，不启动 Unity/MCP，不修改生产算法，不声明代表性
Full Rebuild 性能。

## Method

- Selector: `focused-provider-scaling-diagnostic`
- Run: `task121-provider-scaling-attribution`
- Budget: 600 seconds
- Input: generated four-shape warm corpus, 32 resources, fixed equal work
- Paired cells: P1/P2 for isolated Provider path, F1/F2 for full v2 candidate path
- Three paired rounds, warmup and measured pass per cell
- Metrics: wall, process CPU, allocation, GC, route/provider union and cumulative
  intervals, overlap time, bridge phases, Writer resources, capacity waits and
  candidate timing

## Result — 2026-10-19

Functional **PASS** / Evidence **WARNING** / attribution **INCONCLUSIVE**.

- All 12 measurements completed and joined; all adjacent ordinary-route cases
  passed.
- P2 had real route/provider overlap, but its median wall time was `0.7437s`
  versus P1 `0.6539s`; median width ratio `0.8791`, so isolated Provider scaling
  was slower and did not satisfy the decision rule.
- F2 had real route overlap: median cumulative route time `2464.6ms` versus
  union `1236.3ms`; F1 had no overlap and both were width bounded.
- Full-path median wall time was F1 `7.6852s` and F2 `7.6209s`; ratio `1.0084`.
  This is effectively unchanged and below the accepted signal threshold.
- F2 increased median process CPU (`10.45s` vs `9.84s`) and bridge phase work;
  median bridge synchronous wait was `1.138s` versus `0.338s` for F1.
- Writer elapsed time remained approximately `2.6s` in both cells, while queue
  high-water remained 16 logical messages and capacity wait was zero. The
  observed route overlap therefore did not establish an end-to-end bottleneck
  removal or speedup.

The retained comparison reports the decision as:
`INCONCLUSIVE: P scaling signal not established under fixed duration/range rule;
stop at generated workload/noise gap; core/resource attribution needs
discriminating evidence.`

Evidence receipt:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task121-provider-scaling-attribution/result.json`

Comparison:
`.codex-artifacts/unityresdb-validation/evidence/project-service/task121-provider-scaling-attribution/provider-scaling/comparison.json`

## Boundary

This result confirms that identity-only/ordinary overlap is functionally safe,
but it does not prove that overlap improves representative workload wall time.
The likely limiting region in this synthetic run is downstream bridge/Writer
serialization and its associated CPU work, not route admission. A further
measurement would require a separately agreed discriminating workload or phase
instrumentation; no automatic optimization or representative run follows this
task.
