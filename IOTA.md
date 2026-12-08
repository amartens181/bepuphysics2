# The iota branch

[bepu/bepuphysics2](https://github.com/bepu/bepuphysics2) at `29ed4668` (2026-10-10, the `2.5.0-beta.33` tag) and the
commits below, built for the IotaParticle game fleet. Upstream's `README.md` is unchanged; this file is ours. Apache-2.0,
as upstream (`LICENSE.md`); every changed C# line carries a `//FORK:` or `//HOT n` comment.

| Commit | Change | Upstream |
|---|---|---|
| A fallback-batch contact with a kinematic is removed without a crash | Issue 425: a dynamic leaves the fallback batch first, the batch drops its table, and the kinematic on the same contact then looks itself up in it | a PR candidate |
| A serialized tree of one leaf loads with its root node | `Tree(Span<byte>, BufferPool)` read `LeafCount - 1` nodes | a PR candidate |
| arm64 and SSE-only x64 transpose body state 4 lanes at a time | `Transpose4` on `Vector128`, used by gather/scatter, the bundle masks and `Bodies.IsKinematic` / `HasLockedInertia`, where upstream had an AVX path and a scalar loop | a PR candidate, with bench numbers on both architectures |
| The binned tree builder reads its split axis without a vector spill off AVX | `ComputeBinIndex` picks the lane by branch where upstream did a variable-index `GetElement`, which arm64 compiles to a store and a reload | a PR candidate |
| Our build files | `Bepu.props`: no strong-name key, net11.0, upstream's Release defines in every configuration, upstream's package metadata | ours only |
| The hot-path marks | the `//HOT n` comments below | ours only |

Upstream's friction fix (`3bd72d22`: a convex manifold no longer applies friction / N) is part of `29ed4668`, so it is
carried as upstream wrote it.

## Versions

IotaParticle pins a commit of this branch and packs it itself: `BepuPhysics` and `BepuUtilities` at
`2.5.0-iota.g<first 12 hex of the commit>`, into a local feed (IotaParticle's `games/GameKit/GameKit.Physics/README.md`).
A new commit is a new version, so a package cache never serves an old build under a new pin. Nothing here is
published to nuget.org.

## Measured

IotaParticle's `Bepu.Bench` steps two fixed scenes through its kit's world, single-threaded: `stacks`, 2,592 resting
boxes in towers (solver-bound), and `rubble`, 1,536 mixed convexes on a triangle mesh (collision-bound). Apple M3 Pro,
arm64, .NET 11, 2026-12-06 (before the friction fix was taken), six interleaved runs of 500 steps:

| Scene | Scalar gather/scatter (upstream) | 4-wide (`Transpose4`) | |
|---|---|---|---|
| stacks | 3.88 ms | 3.10 ms | -20% |
| rubble | 3.68 ms | 3.05 ms | -17% |

Both arms end on the same state hashes. Whole-process instructions retired fell 5 to 6%.

A binned tree build (`new Mesh`, `new BigCompound`; Gemini builds one per terrain and island chunk as it loads), same machine, 2026-12-07, median of 25 builds, three interleaved runs:

| Mesh | Variable-index lane (upstream) | Branch on the axis | |
|---|---|---|---|
| grid, 131,072 triangles | 14.6-15.3 ms | 14.1-14.3 ms | -3 to -7% |
| soup, 120,000 triangles | 26.2-26.5 ms | 22.7-25.1 ms | -5 to -14% |

Both build byte-identical trees (SHA-256 of the nodes). A `Vector128` table lookup (`TBL`) measured the same as the branch.

## Hot paths

Where a step goes on arm64 once the transposes are vectorized, ranked from sampled stacks over both scenes (a ranking,
not shares: the sampler is safepoint-biased). Each is marked `//HOT n` in the source.

1. **The contact solve**: `Solver.Solve` and `TwoBodyTypeProcessor.WarmStart` / `Solve` over the `Contact4` batches.
   A NEON bundle is 4 lanes where AVX2 has 8, so arm64 runs twice the bundles. Candidates: fused multiply-add in the
   contact functions (`Vector128.FusedMultiplyAdd` on every platform keeps x64 and arm64 agreeing, but moves every
   result once), and prefetching the next bundle's bodies, which upstream left commented out.
2. **`BoxPairTester.Test`**: the dearest pair test of a stacked scene.
3. **`NarrowPhase.UpdateConstraint`** and `HandleOverlap`: scalar bookkeeping once per touching pair every step.
4. **The broad phase pair walk**: `Tree.GetOverlapsBetweenDifferentNodes`, scalar per node pair.
5. **`DepthRefiner.FindMinimumDepth`**: every cylinder pair. A game that can use a capsule or a box instead should.
6. **`MeshReduction.ReduceManifolds`**: scalar, once per convex resting on a mesh.

Not on IotaParticle's path, left as upstream has them: `MathHelper.FastReciprocal` / `FastReciprocalSquareRoot`,
`Tree.LeftPack` (AVX2 only, uncalled) and an SSE4.1 blend in `BoundingBox`.

## Taking a newer upstream

Rebase this branch onto the new upstream commit, keep the `//FORK:` lines, drop a commit upstream has merged, and
update the commit named at the top. Then pin the new tip in IotaParticle and measure what moved: a change to contacts
or friction moves TornadoTouchdown's marks and Ballista's recorded solutions.

## Sending a change upstream

Branch from upstream's master, cherry-pick the one commit, and open the pull request from that branch; never from
`iota`, which carries our build files.
