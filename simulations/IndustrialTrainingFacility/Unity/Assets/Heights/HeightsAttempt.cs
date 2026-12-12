using System;
using System.Linq;

namespace VRAcademy.Heights
{
    public sealed class HeightsAttempt
    {
        public enum Stage { Brief, Locate, Decide, Record, Debrief, Assessment, Result }
        // The same stable text keys are used by both localizations.
        public static readonly string[] Stations = { "order", "aisle", "harness", "gate", "tool", "radio" };
        public const int QuestionCount = 5;
        public const int PassCount = 4;
        readonly Random random = new Random();
        public Stage Phase { get; private set; }
        public int Step { get; private set; }
        public int Number { get; private set; }
        public int Attempts { get; private set; }
        public int Misses { get; private set; }
        public int[] Paper { get; private set; } = Array.Empty<int>();
        public int[] Given { get; private set; } = Array.Empty<int>();
        public int[] Order { get; private set; } = Array.Empty<int>();
        public string Tag { get; private set; }
        public int Correct => Given.Count(a => a == 0);

        public void Start()
        {
            if (Phase != Stage.Brief && Phase != Stage.Result) return;
            Step = Number = Misses = Attempts = 0;
            Paper = Given = Array.Empty<int>();
            Phase = Stage.Locate;
        }
        public void Inspect()
        {
            if (Phase != Stage.Locate) return;
            Phase = Stage.Decide;
            Order = Shuffle(new[]{0,1,2});
        }
        public bool Answer(int visibleIndex)
        {
            if ((Phase != Stage.Decide && Phase != Stage.Assessment) || visibleIndex < 0 || visibleIndex >= Order.Length) return false;
            int answer = Order[visibleIndex];
            if (Phase == Stage.Decide)
            {
                if (answer != 0) { Misses++; return false; }
                if (Step == 0 || Step == 4) {
                    Tag = "NW-"+random.Next(Step==0 ? 1000 : 5000,Step==0 ? 5000 : 10000);
                    Phase = Stage.Record;
                } else Phase = Stage.Debrief;
                return true;
            }
            Given[Number++] = answer;
            if (Number == QuestionCount) Phase = Stage.Result;
            else Order = Shuffle(new[]{0,1,2});
            return true;
        }
        public bool Record(string observed)
        {
            if (Phase != Stage.Record) return false;
            if (!string.Equals(Tag,observed.Trim(),StringComparison.OrdinalIgnoreCase)) { Misses++; return false; }
            Phase = Stage.Debrief;
            return true;
        }
        public void Continue()
        {
            if (Phase != Stage.Debrief) return;
            Step++;
            if (Step == Stations.Length) BeginTest();
            else Phase = Stage.Locate;
        }
        public void BeginTest()
        {
            if (Step != Stations.Length || (Phase != Stage.Debrief && Phase != Stage.Result)) return;
            var next = Enumerable.Range(0,QuestionCount).Select(i=>2*i+random.Next(2)).ToArray();
            if (Paper.Length > 0 && next.All(q=>Paper.Contains(q))) next[0] ^= 1;
            Paper = Shuffle(next);
            Given = Enumerable.Repeat(-1,QuestionCount).ToArray();
            Order = Shuffle(new[]{0,1,2});
            Attempts++;
            Number = 0;
            Phase = Stage.Assessment;
        }
        int[] Shuffle(int[] items)
        {
            for (int i=items.Length-1;i>0;i--)
            {
                int j=random.Next(i+1);
                (items[i],items[j])=(items[j],items[i]);
            }
            return items;
        }
    }
}
