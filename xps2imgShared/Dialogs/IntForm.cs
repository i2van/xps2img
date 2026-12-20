using System.ComponentModel;

namespace Xps2Img.Shared.Dialogs
{
    public partial class IntForm : BaseForm, IFormValue<int?>
    {
        public IntForm() =>
            InitializeComponent();

        protected override bool CanClose()
        {
            Value = intControl.SelectedValue;
            return true;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int DefaultValue
        {
            set => intControl.DefaultValue = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int? Value
        {
            get => intControl.Value;
            set => intControl.Value = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MinValue
        {
            set => intControl.MinValue = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MaxValue
        {
            set => intControl.MaxValue = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int TrackBarLargeChange
        {
            set => intControl.TrackBarLargeChange = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int TrackBarTickFrequency
        {
            set => intControl.TrackBarTickFrequency = value;
        }
        
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Title
        {
            set => intControl.Title = value;
        }
        
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int[] Values
        {
            set => intControl.Values = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public object[] Objects
        {
            set => intControl.Objects = value;
        }
    }
}
