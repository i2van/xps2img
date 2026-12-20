using System.Windows.Forms;

namespace Xps2ImgUI.Controls.PropertyGridEx
{
    public partial class PropertyGridEx
    {
        public class EditAutoComplete
        {
            public string PropName { get; }
            public AutoCompleteMode AutoCompleteMode { get; }
            public AutoCompleteSource AutoCompleteSource { get; }

            public EditAutoComplete(string propName, AutoCompleteSource autoCompleteSource, AutoCompleteMode autoCompleteMode = AutoCompleteMode.SuggestAppend)
            {
                PropName = propName;
                AutoCompleteMode = autoCompleteMode;
                AutoCompleteSource = autoCompleteSource;
            }
        }
    }
}
