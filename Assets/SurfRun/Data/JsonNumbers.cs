// Exact JSON number handling, independent of the runtime's double parser and
// formatter (Mono's double.Parse / "R" formatting are not guaranteed to be
// correctly rounded; CoreCLR's are). A number's text is read digit by digit
// into a BigInteger fraction and turned into the nearest double with integer
// arithmetic, round half to even, subnormals included: the same double
// JavaScript's JSON.parse gives. (System.Decimal is not used for this: its 28
// fractional digits cannot hold a 17-digit value below about 1e-11.)
using System;
using System.Globalization;
using System.Numerics;
using Newtonsoft.Json.Linq;

namespace SurfRun.Data
{
    public static class JsonNumbers
    {
        private static readonly BigInteger Two52 = BigInteger.One << 52;
        private static readonly BigInteger Two53 = BigInteger.One << 53;

        /// <summary>Converts a JSON number token (integer or float) to the nearest double.</summary>
        public static double ToDouble(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined)
                throw new FormatException("expected a number, got null");
            var v = token as JValue;
            if (v == null) throw new FormatException("expected a number at " + token.Path);
            switch (token.Type)
            {
                case JTokenType.Integer:
                    if (v.Value is BigInteger) return BigToDouble((BigInteger)v.Value, BigInteger.One, false);
                    return (double)Convert.ToInt64(v.Value, CultureInfo.InvariantCulture);
                case JTokenType.Float:
                    if (v.Value is decimal) return DecimalToDouble((decimal)v.Value);
                    if (v.Value is double) return (double)v.Value;
                    return Convert.ToDouble(v.Value, CultureInfo.InvariantCulture);
                default:
                    throw new FormatException("expected a number at " + token.Path + ", got " + token.Type);
            }
        }

        /// <summary>Exact decimal to nearest double (round half to even).</summary>
        public static double DecimalToDouble(decimal d)
        {
            int[] bits = decimal.GetBits(d);
            bool neg = (bits[3] & unchecked((int)0x80000000)) != 0;
            int scale = (bits[3] >> 16) & 0xFF;
            var m = new BigInteger((uint)bits[2]);
            m = (m << 32) | new BigInteger((uint)bits[1]);
            m = (m << 32) | new BigInteger((uint)bits[0]);
            return BigToDouble(m, BigInteger.Pow(10, scale), neg);
        }

        /// <summary>Nearest double to +-(num / den), num &gt;= 0, den &gt; 0.</summary>
        public static double BigToDouble(BigInteger num, BigInteger den, bool neg)
        {
            if (num.Sign < 0)
            {
                num = -num;
                neg = !neg;
            }
            if (num.IsZero) return neg ? -0.0 : 0.0;
            // q = num / (den * 2^e) must land in [2^52, 2^53)
            int e = (int)Math.Floor(BigInteger.Log(num, 2) - BigInteger.Log(den, 2)) - 52;
            BigInteger q, rem, d;
            while (true)
            {
                BigInteger n = num;
                d = den;
                if (e > 0) d <<= e;
                else if (e < 0) n <<= -e;
                q = BigInteger.DivRem(n, d, out rem);
                if (q >= Two53) { e++; continue; }
                if (q < Two52) { e--; continue; }
                break;
            }
            if (e < -1074)
            {
                // subnormal (or rounds to zero): the last bit is worth 2^-1074
                e = -1074;
                q = BigInteger.DivRem(num << 1074, den, out rem);
                d = den;
            }
            int cmp = (rem * 2).CompareTo(d);
            if (cmp > 0 || (cmp == 0 && !q.IsEven)) q += 1;
            if (q == Two53)
            {
                q >>= 1;
                e++;
            }
            if (e + 52 > 1023) return neg ? double.NegativeInfinity : double.PositiveInfinity;
            if (q.IsZero) return neg ? -0.0 : 0.0;
            double r = SurfRun.Sim.SimMath.ScaleB((double)(long)q, e);
            return neg ? -r : r;
        }

        /// <summary>
        /// Exact parse of a decimal number text (JSON grammar, also a leading '+'
        /// and a bare '.5' / '5.'): the correctly rounded double, as JSON.parse
        /// gives, without the runtime's double.Parse. Overflow gives +-Infinity,
        /// underflow +-0.
        /// </summary>
        public static double Parse(string s)
        {
            double r;
            if (!TryParse(s, out r)) throw new FormatException("not a number: \"" + s + "\"");
            return r;
        }

        /// <summary>Parse that returns false instead of throwing on malformed text.</summary>
        public static bool TryParse(string s, out double result)
        {
            result = 0;
            if (s == null) return false;
            int i = 0, n = s.Length;
            bool neg = false;
            if (i < n && (s[i] == '-' || s[i] == '+'))
            {
                neg = s[i] == '-';
                i++;
            }
            var mant = BigInteger.Zero;
            int digits = 0;     // significant digits kept in mant (leading zeros dropped)
            int exp10 = 0;      // value = mant * 10^exp10
            bool any = false;
            for (; i < n && s[i] >= '0' && s[i] <= '9'; i++)
            {
                any = true;
                if (digits == 0 && s[i] == '0') continue;
                mant = mant * 10 + (s[i] - '0');
                digits++;
            }
            if (i < n && s[i] == '.')
            {
                i++;
                for (; i < n && s[i] >= '0' && s[i] <= '9'; i++)
                {
                    any = true;
                    exp10--;
                    if (digits == 0 && s[i] == '0') continue;
                    mant = mant * 10 + (s[i] - '0');
                    digits++;
                }
            }
            if (!any) return false;
            if (i < n && (s[i] == 'e' || s[i] == 'E'))
            {
                i++;
                bool eneg = false;
                if (i < n && (s[i] == '-' || s[i] == '+'))
                {
                    eneg = s[i] == '-';
                    i++;
                }
                if (i >= n || s[i] < '0' || s[i] > '9') return false;
                long ev = 0;
                for (; i < n && s[i] >= '0' && s[i] <= '9'; i++)
                {
                    if (ev < 1000000000L) ev = ev * 10 + (s[i] - '0');
                }
                long total = exp10 + (eneg ? -ev : ev);
                exp10 = (int)Math.Max(-2000000000L, Math.Min(2000000000L, total));
            }
            if (i != n) return false;
            if (mant.IsZero)
            {
                result = neg ? -0.0 : 0.0;
                return true;
            }
            // mant has `digits` digits, so the value lies in [10^(m-1), 10^m) with m = digits + exp10
            long mag = (long)digits + exp10;
            if (mag > 310)
            {
                result = neg ? double.NegativeInfinity : double.PositiveInfinity;
                return true;
            }
            if (mag < -324)
            {
                // below 1e-325, under half the smallest subnormal (4.9e-324)
                result = neg ? -0.0 : 0.0;
                return true;
            }
            result = exp10 >= 0
                ? BigToDouble(mant * BigInteger.Pow(10, exp10), BigInteger.One, neg)
                : BigToDouble(mant, BigInteger.Pow(10, -exp10), neg);
            return true;
        }

        /// <summary>
        /// Formats a double so that JavaScript's JSON.parse reads back the same bits:
        /// whole numbers below 2^53 as integers, otherwise the shortest form that
        /// round-trips (verified with the exact parser), falling back to 17 digits.
        /// </summary>
        public static string Format(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x)) throw new ArgumentException("JSON cannot hold " + x);
            if (x == Math.Floor(x) && Math.Abs(x) < 9007199254740992.0)
                return ((long)x).ToString(CultureInfo.InvariantCulture);
            string r = x.ToString("R", CultureInfo.InvariantCulture);
            try
            {
                if (BitConverter.DoubleToInt64Bits(Parse(r)) == BitConverter.DoubleToInt64Bits(x)) return r;
            }
            catch (FormatException)
            {
            }
            return x.ToString("G17", CultureInfo.InvariantCulture);
        }
    }
}
