using System;

namespace BCRacetiming.Core.Merge
{
    public enum LaptopRoleKind { Start, Split, Finish, Reporting }

    /// <summary>What a timing laptop is responsible for, e.g. "Start", "Split3", "Finish", "Reporting".</summary>
    public struct LaptopRole
    {
        public LaptopRoleKind Kind { get; private set; }
        /// <summary>1..10 for Split roles, otherwise 0.</summary>
        public int SplitNo { get; private set; }

        public static LaptopRole Start { get { return new LaptopRole { Kind = LaptopRoleKind.Start }; } }
        public static LaptopRole Finish { get { return new LaptopRole { Kind = LaptopRoleKind.Finish }; } }
        public static LaptopRole Reporting { get { return new LaptopRole { Kind = LaptopRoleKind.Reporting }; } }
        public static LaptopRole Split(int n)
        {
            if (n < 1 || n > 10) throw new ArgumentOutOfRangeException("n");
            return new LaptopRole { Kind = LaptopRoleKind.Split, SplitNo = n };
        }

        /// <summary>Finish and Reporting laptops carry the full roster.</summary>
        public bool IsMaster { get { return Kind == LaptopRoleKind.Finish || Kind == LaptopRoleKind.Reporting; } }

        public static bool TryParse(string value, out LaptopRole role)
        {
            role = default(LaptopRole);
            if (string.IsNullOrWhiteSpace(value)) return false;
            var v = value.Trim().ToLowerInvariant().Replace(" ", "");
            if (v == "start") { role = Start; return true; }
            if (v == "finish") { role = Finish; return true; }
            if (v == "reporting" || v == "report") { role = Reporting; return true; }
            int n;
            if (v.StartsWith("split") && int.TryParse(v.Substring(5), out n) && n >= 1 && n <= 10)
            { role = Split(n); return true; }
            return false;
        }

        public override string ToString()
        {
            return Kind == LaptopRoleKind.Split ? "Split" + SplitNo : Kind.ToString();
        }
    }
}
