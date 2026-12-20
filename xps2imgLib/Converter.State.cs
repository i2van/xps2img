namespace Xps2ImgLib
{
    public partial class Converter
    {
        public class State
        {
            public int ActivePage { get; set; }
            public int ActivePageIndex { get; set; }

            // ReSharper disable once MemberCanBePrivate.Global
            public int LastPage { get; private set; }

            // ReSharper disable once MemberCanBePrivate.Global
            public int TotalPages { get; private set; }

            public bool HasPageCount =>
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
}