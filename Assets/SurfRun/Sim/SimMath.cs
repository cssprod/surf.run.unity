// Deterministic maths for the simulation. Everything here reproduces what the
// web reference build (V8 JavaScript) computes, bit for bit:
//  - Cos is a port of fdlibm's cos as shipped in V8 (src/base/ieee754.cc,
//    the fdlibm_cos / __kernel_cos / __kernel_sin / __ieee754_rem_pio2 /
//    __kernel_rem_pio2 family). Never use System.Math.Cos or Mathf in the sim:
//    their results depend on the platform's C library.
//  - JsRound, JsMin, JsMax follow ECMAScript Math.round / Math.min / Math.max,
//    including signed zero and NaN, so they do not depend on the runtime's
//    System.Math.Max/Min behaviour (which differs between Mono and CoreCLR).
//
// fdlibm: Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved.
// Developed at SunSoft, a Sun Microsystems, Inc. business. Permission to use,
// copy, modify, and distribute this software is freely granted, provided that
// this notice is preserved. Modified by the V8 project authors (2016) and
// ported to C# for Surf Run.
using System;

namespace SurfRun.Sim
{
    public static class SimMath
    {
        /// <summary>PI / 180, computed exactly as the web build does.</summary>
        public const double Deg = Math.PI / 180.0;

        // --- ECMAScript helpers ---------------------------------------------------

        /// <summary>ECMAScript Math.round: nearest integer, halves toward +infinity, keeps -0.</summary>
        public static double JsRound(double x)
        {
            // Same as V8's lowering: ceil, then step back if that went more than half up.
            double r = Math.Ceiling(x);
            if (r - 0.5 > x) r -= 1.0;
            return r;
        }

        /// <summary>ECMAScript Math.max for two arguments (NaN wins; +0 beats -0).</summary>
        public static double JsMax(double a, double b)
        {
            if (double.IsNaN(a) || double.IsNaN(b)) return double.NaN;
            if (a > b) return a;
            if (b > a) return b;
            // equal: only signed zeros can differ
            if (a == 0 && IsNegativeZero(a)) return b;
            return a;
        }

        /// <summary>ECMAScript Math.min for two arguments (NaN wins; -0 beats +0).</summary>
        public static double JsMin(double a, double b)
        {
            if (double.IsNaN(a) || double.IsNaN(b)) return double.NaN;
            if (a < b) return a;
            if (b < a) return b;
            if (a == 0 && IsNegativeZero(b)) return b;
            return a;
        }

        /// <summary>The web sim's clamp: x &lt; lo ? lo : x &gt; hi ? hi : x (keeps -0 and NaN as is).</summary>
        public static double Clamp(double x, double lo, double hi)
        {
            return x < lo ? lo : x > hi ? hi : x;
        }

        public static bool IsNegativeZero(double x)
        {
            return BitConverter.DoubleToInt64Bits(x) == unchecked((long)0x8000000000000000UL);
        }

        // --- word access ------------------------------------------------------------

        private static int HighWord(double d)
        {
            return (int)(BitConverter.DoubleToInt64Bits(d) >> 32);
        }

        private static uint LowWord(double d)
        {
            return unchecked((uint)BitConverter.DoubleToInt64Bits(d));
        }

        private static double FromWords(int hi, uint lo)
        {
            ulong bits = ((ulong)unchecked((uint)hi) << 32) | lo;
            return BitConverter.Int64BitsToDouble(unchecked((long)bits));
        }

        private static double SetHighWord(double d, int hi)
        {
            return FromWords(hi, LowWord(d));
        }

        private static double SetLowWord(double d, uint lo)
        {
            return FromWords(HighWord(d), lo);
        }

        /// <summary>x * 2^n, exact (as C scalbn for the normal results fdlibm needs).</summary>
        public static double ScaleB(double x, int n)
        {
            // Split large exponents so each factor is a normal power of two.
            while (n > 1023)
            {
                x *= Pow2(1023);
                n -= 1023;
            }
            while (n < -1022)
            {
                // keep 53 bits of headroom so an intermediate does not go subnormal early
                x *= Pow2(-969);
                n += 969;
            }
            return x * Pow2(n);
        }

        private static double Pow2(int n)
        {
            // n in [-1022, 1023]
            return BitConverter.Int64BitsToDouble((long)(n + 1023) << 52);
        }

        // --- cos ---------------------------------------------------------------------

        /// <summary>Cosine of x radians, bit-identical to V8's Math.cos (fdlibm).</summary>
        public static double Cos(double x)
        {
            int ix = HighWord(x) & 0x7FFFFFFF;
            if (ix <= 0x3FE921FB)
            {
                // |x| ~< pi/4
                return KernelCos(x, 0.0);
            }
            if (ix >= 0x7FF00000)
            {
                // cos(Inf or NaN) is NaN
                return x - x;
            }
            double y0, y1;
            int n = RemPio2(x, out y0, out y1);
            switch (n & 3)
            {
                case 0: return KernelCos(y0, y1);
                case 1: return -KernelSin(y0, y1, 1);
                case 2: return -KernelCos(y0, y1);
                default: return KernelSin(y0, y1, 1);
            }
        }

        private const double C1 = 4.16666666666666019037e-02;  /* 0x3FA55555, 0x5555554C */
        private const double C2 = -1.38888888888741095749e-03; /* 0xBF56C16C, 0x16C15177 */
        private const double C3 = 2.48015872894767294178e-05;  /* 0x3EFA01A0, 0x19CB1590 */
        private const double C4 = -2.75573143513906633035e-07; /* 0xBE927E4F, 0x809C52AD */
        private const double C5 = 2.08757232129817482790e-09;  /* 0x3E21EE9E, 0xBDB4B1C4 */
        private const double C6 = -1.13596475577881948265e-11; /* 0xBDA8FAE9, 0xBE8838D4 */

        /// <summary>fdlibm __kernel_cos: cos(x + y) on [-pi/4, pi/4], y the tail of x.</summary>
        private static double KernelCos(double x, double y)
        {
            int ix = HighWord(x) & 0x7FFFFFFF;
            if (ix < 0x3E400000)
            {
                // |x| < 2**-27
                if ((int)x == 0) return 1.0;
            }
            double z = x * x;
            double r = z * (C1 + z * (C2 + z * (C3 + z * (C4 + z * (C5 + z * C6)))));
            if (ix < 0x3FD33333)
            {
                // |x| < 0.3
                return 1.0 - (0.5 * z - (z * r - x * y));
            }
            double qx;
            if (ix > 0x3FE90000)
            {
                // x > 0.78125
                qx = 0.28125;
            }
            else
            {
                qx = FromWords(ix - 0x00200000, 0); // x/4
            }
            double iz = 0.5 * z - qx;
            double a = 1.0 - qx;
            return a - (iz - (z * r - x * y));
        }

        private const double S1 = -1.66666666666666324348e-01; /* 0xBFC55555, 0x55555549 */
        private const double S2 = 8.33333333332248946124e-03;  /* 0x3F811111, 0x1110F8A6 */
        private const double S3 = -1.98412698298579493134e-04; /* 0xBF2A01A0, 0x19C161D5 */
        private const double S4 = 2.75573137070700676789e-06;  /* 0x3EC71DE3, 0x57B1FE7D */
        private const double S5 = -2.50507602534068634195e-08; /* 0xBE5AE5E6, 0x8A2B9CEB */
        private const double S6 = 1.58969099521155010221e-10;  /* 0x3DE5D93A, 0x5ACFD57C */

        /// <summary>fdlibm __kernel_sin: sin(x + y) on [-pi/4, pi/4]; iy = 0 means y is 0.</summary>
        private static double KernelSin(double x, double y, int iy)
        {
            int ix = HighWord(x) & 0x7FFFFFFF;
            if (ix < 0x3E400000)
            {
                // |x| < 2**-27
                if ((int)x == 0) return x;
            }
            double z = x * x;
            double v = z * x;
            double r = S2 + z * (S3 + z * (S4 + z * (S5 + z * S6)));
            if (iy == 0)
            {
                return x + v * (S1 + z * r);
            }
            return x - ((z * (0.5 * y - v * r) - y) - v * S1);
        }

        // Table of constants for 2/pi, 396 hex digits (476 decimal) of 2/pi.
        private static readonly int[] TwoOverPi =
        {
            0xA2F983, 0x6E4E44, 0x1529FC, 0x2757D1, 0xF534DD, 0xC0DB62, 0x95993C,
            0x439041, 0xFE5163, 0xABDEBB, 0xC561B7, 0x246E3A, 0x424DD2, 0xE00649,
            0x2EEA09, 0xD1921C, 0xFE1DEB, 0x1CB129, 0xA73EE8, 0x8235F5, 0x2EBB44,
            0x84E99C, 0x7026B4, 0x5F7E41, 0x3991D6, 0x398353, 0x39F49C, 0x845F8B,
            0xBDF928, 0x3B1FF8, 0x97FFDE, 0x05980F, 0xEF2F11, 0x8B5A0A, 0x6D1F6D,
            0x367ECF, 0x27CB09, 0xB74F46, 0x3F669E, 0x5FEA2D, 0x7527BA, 0xC7EBE5,
            0xF17B3D, 0x0739F7, 0x8A5292, 0xEA6BFB, 0x5FB11F, 0x8D5D08, 0x560330,
            0x46FC7B, 0x6BABF0, 0xCFBC20, 0x9AF436, 0x1DA9E3, 0x91615E, 0xE61B08,
            0x659985, 0x5F14A0, 0x68408D, 0xFFD880, 0x4D7327, 0x310606, 0x1556CA,
            0x73A8C9, 0x60E27B, 0xC08C6B,
        };

        private static readonly int[] Npio2Hw =
        {
            0x3FF921FB, 0x400921FB, 0x4012D97C, 0x401921FB, 0x401F6A7A, 0x4022D97C,
            0x4025FDBB, 0x402921FB, 0x402C463A, 0x402F6A7A, 0x4031475C, 0x4032D97C,
            0x40346B9C, 0x4035FDBB, 0x40378FDB, 0x403921FB, 0x403AB41B, 0x403C463A,
            0x403DD85A, 0x403F6A7A, 0x40407E4C, 0x4041475C, 0x4042106C, 0x4042D97C,
            0x4043A28C, 0x40446B9C, 0x404534AC, 0x4045FDBB, 0x4046C6CB, 0x40478FDB,
            0x404858EB, 0x404921FB,
        };

        private const double Half = 5.00000000000000000000e-01;
        private const double Two24 = 1.67772160000000000000e+07;
        private const double Invpio2 = 6.36619772367581382433e-01; /* 0x3FE45F30, 0x6DC9C883 */
        private const double Pio2_1 = 1.57079632673412561417e+00;  /* 0x3FF921FB, 0x54400000 */
        private const double Pio2_1t = 6.07710050650619224932e-11; /* 0x3DD0B461, 0x1A626331 */
        private const double Pio2_2 = 6.07710050630396597660e-11;  /* 0x3DD0B461, 0x1A600000 */
        private const double Pio2_2t = 2.02226624879595063154e-21; /* 0x3BA3198A, 0x2E037073 */
        private const double Pio2_3 = 2.02226624871116645580e-21;  /* 0x3BA3198A, 0x2E000000 */
        private const double Pio2_3t = 8.47842766036889956997e-32; /* 0x397B839A, 0x252049C1 */

        /// <summary>fdlibm __ieee754_rem_pio2: x - n*pi/2 as y0 + y1; returns n.</summary>
        private static int RemPio2(double x, out double y0, out double y1)
        {
            double z, w, t, r, fn;
            int hx = HighWord(x);
            int ix = hx & 0x7FFFFFFF;
            int n, i, j;
            if (ix <= 0x3FE921FB)
            {
                // |x| ~<= pi/4, no reduction needed
                y0 = x;
                y1 = 0;
                return 0;
            }
            if (ix < 0x4002D97C)
            {
                // |x| < 3pi/4, special case with n = +-1
                if (hx > 0)
                {
                    z = x - Pio2_1;
                    if (ix != 0x3FF921FB)
                    {
                        // 33+53 bit pi is good enough
                        y0 = z - Pio2_1t;
                        y1 = (z - y0) - Pio2_1t;
                    }
                    else
                    {
                        // near pi/2, use 33+33+53 bit pi
                        z -= Pio2_2;
                        y0 = z - Pio2_2t;
                        y1 = (z - y0) - Pio2_2t;
                    }
                    return 1;
                }
                z = x + Pio2_1;
                if (ix != 0x3FF921FB)
                {
                    y0 = z + Pio2_1t;
                    y1 = (z - y0) + Pio2_1t;
                }
                else
                {
                    z += Pio2_2;
                    y0 = z + Pio2_2t;
                    y1 = (z - y0) + Pio2_2t;
                }
                return -1;
            }
            if (ix <= 0x413921FB)
            {
                // |x| ~<= 2^19*(pi/2), medium size
                t = Math.Abs(x);
                n = (int)(t * Invpio2 + Half);
                fn = (double)n;
                r = t - fn * Pio2_1;
                w = fn * Pio2_1t; // 1st round good to 85 bit
                if (n < 32 && ix != Npio2Hw[n - 1])
                {
                    y0 = r - w; // quick check no cancellation
                }
                else
                {
                    j = ix >> 20;
                    y0 = r - w;
                    int high = HighWord(y0);
                    i = j - ((high >> 20) & 0x7FF);
                    if (i > 16)
                    {
                        // 2nd iteration needed, good to 118
                        t = r;
                        w = fn * Pio2_2;
                        r = t - w;
                        w = fn * Pio2_2t - ((t - r) - w);
                        y0 = r - w;
                        high = HighWord(y0);
                        i = j - ((high >> 20) & 0x7FF);
                        if (i > 49)
                        {
                            // 3rd iteration needed, 151 bits acc
                            t = r;
                            w = fn * Pio2_3;
                            r = t - w;
                            w = fn * Pio2_3t - ((t - r) - w);
                            y0 = r - w;
                        }
                    }
                }
                y1 = (r - y0) - w;
                if (hx < 0)
                {
                    y0 = -y0;
                    y1 = -y1;
                    return -n;
                }
                return n;
            }
            // all other (large) arguments
            if (ix >= 0x7FF00000)
            {
                // inf or NaN
                y0 = y1 = x - x;
                return 0;
            }
            // set z = scalbn(|x|, ilogb(x) - 23)
            z = SetLowWord(0.0, LowWord(x));
            int e0 = (ix >> 20) - 1046; // e0 = ilogb(z) - 23
            z = SetHighWord(z, ix - unchecked((int)((uint)e0 << 20)));
            double[] tx = new double[3];
            for (i = 0; i < 2; i++)
            {
                tx[i] = (double)(int)z;
                z = (z - tx[i]) * Two24;
            }
            tx[2] = z;
            int nx = 3;
            while (tx[nx - 1] == 0.0) nx--; // skip zero term
            double[] y = new double[3];
            n = KernelRemPio2(tx, y, e0, nx, 2, TwoOverPi);
            if (hx < 0)
            {
                y0 = -y[0];
                y1 = -y[1];
                return -n;
            }
            y0 = y[0];
            y1 = y[1];
            return n;
        }

        private static readonly int[] InitJk = { 2, 3, 4, 6 };

        private static readonly double[] PIo2 =
        {
            1.57079625129699707031e+00, /* 0x3FF921FB, 0x40000000 */
            7.54978941586159635335e-08, /* 0x3E74442D, 0x00000000 */
            5.39030252995776476554e-15, /* 0x3CF84698, 0x80000000 */
            3.28200341580791294123e-22, /* 0x3B78CC51, 0x60000000 */
            1.27065575308067607349e-29, /* 0x39F01B83, 0x80000000 */
            1.22933308981111328932e-36, /* 0x387A2520, 0x40000000 */
            2.73370053816464559624e-44, /* 0x36E38222, 0x80000000 */
            2.16741683877804819444e-51, /* 0x3569F31D, 0x00000000 */
        };

        private const double Twon24 = 5.96046447753906250000e-08;

        /// <summary>fdlibm __kernel_rem_pio2 (large-argument reduction); returns n &amp; 7.</summary>
        private static int KernelRemPio2(double[] x, double[] y, int e0, int nx, int prec, int[] ipio2)
        {
            int jz, jx, jv, jp, jk, carry, n, i, j, k, m, q0, ih;
            double z, fw;
            int[] iq = new int[20];
            double[] f = new double[20];
            double[] fq = new double[20];
            double[] q = new double[20];

            jk = InitJk[prec];
            jp = jk;

            // determine jx, jv, q0; note that 3 > q0
            jx = nx - 1;
            jv = (e0 - 3) / 24;
            if (jv < 0) jv = 0;
            q0 = e0 - 24 * (jv + 1);

            // set up f[0] to f[jx+jk] where f[jx+jk] = ipio2[jv+jk]
            j = jv - jx;
            m = jx + jk;
            for (i = 0; i <= m; i++, j++)
            {
                f[i] = (j < 0) ? 0.0 : (double)ipio2[j];
            }

            // compute q[0], q[1], ... q[jk]
            for (i = 0; i <= jk; i++)
            {
                for (j = 0, fw = 0.0; j <= jx; j++) fw += x[j] * f[jx + i - j];
                q[i] = fw;
            }

            jz = jk;
            while (true)
            {
                // recompute:
                // distill q[] into iq[] reversingly
                for (i = 0, j = jz, z = q[jz]; j > 0; i++, j--)
                {
                    fw = (double)(int)(Twon24 * z);
                    iq[i] = (int)(z - Two24 * fw);
                    z = q[j - 1] + fw;
                }

                // compute n
                z = ScaleB(z, q0);                // actual value of z
                z -= 8.0 * Math.Floor(z * 0.125); // trim off integer >= 8
                n = (int)z;
                z -= (double)n;
                ih = 0;
                if (q0 > 0)
                {
                    // need iq[jz-1] to determine n
                    i = iq[jz - 1] >> (24 - q0);
                    n += i;
                    iq[jz - 1] -= i << (24 - q0);
                    ih = iq[jz - 1] >> (23 - q0);
                }
                else if (q0 == 0)
                {
                    ih = iq[jz - 1] >> 23;
                }
                else if (z >= 0.5)
                {
                    ih = 2;
                }

                if (ih > 0)
                {
                    // q > 0.5
                    n += 1;
                    carry = 0;
                    for (i = 0; i < jz; i++)
                    {
                        // compute 1 - q
                        j = iq[i];
                        if (carry == 0)
                        {
                            if (j != 0)
                            {
                                carry = 1;
                                iq[i] = 0x1000000 - j;
                            }
                        }
                        else
                        {
                            iq[i] = 0xFFFFFF - j;
                        }
                    }
                    if (q0 > 0)
                    {
                        // rare case: chance is 1 in 12
                        switch (q0)
                        {
                            case 1:
                                iq[jz - 1] &= 0x7FFFFF;
                                break;
                            case 2:
                                iq[jz - 1] &= 0x3FFFFF;
                                break;
                        }
                    }
                    if (ih == 2)
                    {
                        z = 1.0 - z;
                        if (carry != 0) z -= ScaleB(1.0, q0);
                    }
                }

                // check if recomputation is needed
                if (z == 0.0)
                {
                    j = 0;
                    for (i = jz - 1; i >= jk; i--) j |= iq[i];
                    if (j == 0)
                    {
                        // need recomputation
                        for (k = 1; jk >= k && iq[jk - k] == 0; k++)
                        {
                            // k = no. of terms needed
                        }
                        for (i = jz + 1; i <= jz + k; i++)
                        {
                            // add q[jz+1] to q[jz+k]
                            f[jx + i] = ipio2[jv + i];
                            for (j = 0, fw = 0.0; j <= jx; j++) fw += x[j] * f[jx + i - j];
                            q[i] = fw;
                        }
                        jz += k;
                        continue;
                    }
                }
                break;
            }

            // chop off zero terms
            if (z == 0.0)
            {
                jz -= 1;
                q0 -= 24;
                while (iq[jz] == 0)
                {
                    jz--;
                    q0 -= 24;
                }
            }
            else
            {
                // break z into 24-bit if necessary
                z = ScaleB(z, -q0);
                if (z >= Two24)
                {
                    fw = (double)(int)(Twon24 * z);
                    iq[jz] = (int)(z - Two24 * fw);
                    jz += 1;
                    q0 += 24;
                    iq[jz] = (int)fw;
                }
                else
                {
                    iq[jz] = (int)z;
                }
            }

            // convert integer "bit" chunk to floating-point value
            fw = ScaleB(1.0, q0);
            for (i = jz; i >= 0; i--)
            {
                q[i] = fw * iq[i];
                fw *= Twon24;
            }

            // compute PIo2[0,...,jp]*q[jz,...,0]
            for (i = jz; i >= 0; i--)
            {
                for (fw = 0.0, k = 0; k <= jp && k <= jz - i; k++) fw += PIo2[k] * q[i + k];
                fq[jz - i] = fw;
            }

            // compress fq[] into y[] (prec 1 or 2: two doubles)
            fw = 0.0;
            for (i = jz; i >= 0; i--) fw += fq[i];
            y[0] = (ih == 0) ? fw : -fw;
            fw = fq[0] - fw;
            for (i = 1; i <= jz; i++) fw += fq[i];
            y[1] = (ih == 0) ? fw : -fw;
            return n & 7;
        }
    }
}
