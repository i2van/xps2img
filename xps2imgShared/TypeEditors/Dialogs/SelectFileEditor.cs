using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.IO;
using System.Windows.Forms;

using Xps2Img.Shared.Utils;
using Xps2Img.Shared.Utils.UI;

namespace Xps2Img.Shared.TypeEditors.Dialogs
{
    public class SelectFileEditor : SelectFileFolderEditorBase
    {
        public Func<string> Filter { get; set; }
        public string InitialDirectory { get; set; }

        public SelectFileEditor(Func<string> filter)
            : this(filter, null)
        {
        }

        public SelectFileEditor(Func<string> filter, string initialDirectory)
        {
            Filter = filter ?? (() => Resources.Strings.FilterAllFiles);
            InitialDirectory = !string.IsNullOrEmpty(initialDirectory) && PathUtils.TryGetAbsolutePath(initialDirectory, out initialDirectory) ? initialDirectory : DefaultFolder;
        }

        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context) =>
            UITypeEditorEditStyle.Modal;

        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            var fileName = (string)value ?? string.Empty;

            if (!string.IsNullOrEmpty(fileName) && PathUtils.TryGetAbsolutePath(fileName, out var path))
            {
                InitialDirectory = Path.GetDirectoryName(path);
            }

            using (new ModalGuard())
            {
                using (var dialog = new OpenFileDialog { Filter = Filter(), InitialDirectory = InitialDirectory, FileName = Path.GetFileName(fileName) })
                {
                    if (Title != null)
                    {
                        dialog.Title = Title();
                    }

                    var tryCount = 2;

                    while (tryCount-- > 0)
                    {
                        try
                        {
                            if (dialog.ShowDialog() == DialogResult.OK)
                            {
                                return dialog.FileName;
                            }
                            break;
                        }
                        catch
                        {
                            dialog.FileName = string.Empty;
                        }
                    }
                }
            }

            return value;
        }
    }
}
