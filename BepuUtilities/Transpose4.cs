using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

namespace BepuUtilities
{
    //FORK: the whole file. The 4-wide twin of the AVX transposes, for arm64 (NEON) and SSE-only x64.
    /// <summary>
    /// Transposes four 4-float rows into four columns. Its own inverse: bodies to lanes on a gather, lanes to bodies on a scatter.
    /// </summary>
    public static class Transpose4
    {
        /// <summary>
        /// True when bundles are four lanes wide and 128-bit vectors are hardware accelerated.
        /// </summary>
        public static bool IsSupported
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Vector128.IsHardwareAccelerated && System.Numerics.Vector<float>.Count == 4;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Transpose(Vector128<float> r0, Vector128<float> r1, Vector128<float> r2, Vector128<float> r3,
            out Vector128<float> c0, out Vector128<float> c1, out Vector128<float> c2, out Vector128<float> c3)
        {
            if (AdvSimd.Arm64.IsSupported)
            {
                var t0 = AdvSimd.Arm64.ZipLow(r0, r1).AsDouble();
                var t1 = AdvSimd.Arm64.ZipLow(r2, r3).AsDouble();
                var t2 = AdvSimd.Arm64.ZipHigh(r0, r1).AsDouble();
                var t3 = AdvSimd.Arm64.ZipHigh(r2, r3).AsDouble();
                c0 = AdvSimd.Arm64.ZipLow(t0, t1).AsSingle();
                c1 = AdvSimd.Arm64.ZipHigh(t0, t1).AsSingle();
                c2 = AdvSimd.Arm64.ZipLow(t2, t3).AsSingle();
                c3 = AdvSimd.Arm64.ZipHigh(t2, t3).AsSingle();
            }
            else if (Sse.IsSupported)
            {
                var t0 = Sse.UnpackLow(r0, r1);
                var t1 = Sse.UnpackLow(r2, r3);
                var t2 = Sse.UnpackHigh(r0, r1);
                var t3 = Sse.UnpackHigh(r2, r3);
                c0 = Sse.MoveLowToHigh(t0, t1);
                c1 = Sse.MoveHighToLow(t1, t0);
                c2 = Sse.MoveLowToHigh(t2, t3);
                c3 = Sse.MoveHighToLow(t3, t2);
            }
            else
            {
                c0 = Vector128.Create(r0.GetElement(0), r1.GetElement(0), r2.GetElement(0), r3.GetElement(0));
                c1 = Vector128.Create(r0.GetElement(1), r1.GetElement(1), r2.GetElement(1), r3.GetElement(1));
                c2 = Vector128.Create(r0.GetElement(2), r1.GetElement(2), r2.GetElement(2), r3.GetElement(2));
                c3 = Vector128.Create(r0.GetElement(3), r1.GetElement(3), r2.GetElement(3), r3.GetElement(3));
            }
        }
    }
}
