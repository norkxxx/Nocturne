using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Nocturne
{
    internal sealed class RaidTrace
    {
        const int Capacity = 96;
        readonly string[] lines = new string[Capacity];
        int total;
        public void Reset() { Array.Clear(lines, 0, lines.Length); total = 0; }
        public void Add(float seconds, string message)
        {
            if (message.Length > 120) message = message.Substring(0, 120);
            lines[total++ % Capacity] = "T+" + Math.Max(0, seconds).ToString("0.0", CultureInfo.InvariantCulture)
                + "s  " + message.Replace('\n',' ').Replace('\r',' ').Replace('\t',' ');
        }
        public void AppendTo(StringBuilder b)
        {
            b.AppendLine("\nN.O.C. / raid events");
            if (total == 0) b.AppendLine("No events");
            if (total > Capacity) b.AppendLine("Earlier entries omitted: " + (total - Capacity));
            for (int i = Math.Max(0, total - Capacity); i < total; ++i) b.AppendLine(lines[i % Capacity]);
        }
    }
    public partial class Plugin
    {
        readonly RaidTrace timeline = new RaidTrace();
        void Trace(Deployment d, string message)
        {
            if (mission == d) timeline.Add(Time.time - d.start, message);
        }
    }
}
