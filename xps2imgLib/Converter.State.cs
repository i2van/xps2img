namespace Xps2ImgLib;

public partial class Converter
{
    public sealed class State
    {
        public int ActivePage { get; internal set; }
        public int ActivePageIndex { get; internal set; }

        // ReSharper disable once MemberCanBePrivate.Global
        public int LastPage { get; private set; }

        // ReSharper disable once MemberCanBePrivate.Global
        public int TotalPages { get; private set; }

        internal bool HasPageCount =>
            TotalPages != 0;

        public void SetLastAndTotalPages(int lastPage, int totalPages)
        {
            LastPage = lastPage;
            TotalPages = totalPages;
        }

        // ReSharper disable once UnusedMember.Global
        public double Percent =>
            (double)ActivePageIndex / TotalPages * 100;

        public override string ToString() =>
            $"ActivePage: {ActivePage}, ActivePageIndex: {ActivePageIndex}, LastPage: {LastPage}, TotalPages: {TotalPages}";
    }
}
