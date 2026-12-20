using System;

namespace Xps2Img.Shared.Progress
{
    public class Estimated
    {
        private const double PercentThreshold   = 0.001;
        private const double EstimatedThreshold = 0.95;

        private TimeSpan _leftPrev;

        public TimeSpan Elapsed { get; private set; }
        public TimeSpan Left { get; private set; }

        // ReSharper disable once UnusedMember.Global
        public bool IsNone =>
            Elapsed == TimeSpan.Zero;

        public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

        public void Calculate(double percent, bool fromTimer = false)
        {
            if (fromTimer)
            {
                Elapsed += Interval;
            }

            var timeLeft = percent < PercentThreshold
                             ? Interval
                             : TimeSpan.FromSeconds((long) (Elapsed.Ticks / percent * (100 - percent) / TimeSpan.TicksPerSecond));

            if (Math.Min(_leftPrev.TotalMilliseconds, timeLeft.TotalMilliseconds) / Math.Max(_leftPrev.TotalMilliseconds, timeLeft.TotalMilliseconds) < EstimatedThreshold)
            {
                _leftPrev = Left = timeLeft;
            }
            else
            {
                if (fromTimer)
                {
                    Left -= Interval;
                }
            }

            if (Left <= TimeSpan.Zero)
            {
                Left = Interval;
            }
        }

        public string FormatRatio(int pagesTotal, bool clean, string template, string shortTemplate = "") =>
            FormatRatio(pagesTotal, pagesTotal, clean, template, shortTemplate);

        public string FormatRatio(int pagesProcessed, int pagesTotal, bool clean, string template, string shortTemplate = "")
        {
            var timeAbbrev = Resources.Strings.AbbrevSeconds;

            var pp = GetPar(Elapsed.TotalSeconds);
            var ppMinute = GetPar(Elapsed.TotalMinutes);
            var ppHour = GetPar(Elapsed.TotalHours);

            if (pp < 1.0)
            {
                pp = ppMinute;
                timeAbbrev = Resources.Strings.AbbrevMinutes;
            }

            if (pp < 1.0)
            {
                pp = ppHour;
                timeAbbrev = Resources.Strings.AbbrevHours;
            }

            if (pp < 1.0)
            {
                pp = pagesProcessed;
                timeAbbrev = Resources.Strings.AbbrevDays;
            }

            var ppInt = (int)Math.Round(pp);

            return string.Format(clean || pagesProcessed == 0 ? shortTemplate : template,
                                 Elapsed.Hours, Elapsed.Minutes, Elapsed.Seconds,
                                 ppInt, GetPagesString(ppInt), timeAbbrev,
                                 pagesProcessed, pagesTotal);

            double GetPar(double e) => e > 0.001 ? pagesProcessed / e : pagesProcessed;
            string GetPagesString(int p) => p == 1 ? Resources.Strings.AbbrevPage : Resources.Strings.AbbrevPages;

        }

        // ReSharper disable once UnusedMember.Global
        public void Reset() =>
            Elapsed = Left = _leftPrev = new TimeSpan();
    }
}
