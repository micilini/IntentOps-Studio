using System.Windows;
using System.Windows.Controls;
using IntentOps.App.ViewModels;

namespace IntentOps.App.Views;

public partial class ImportConversationsView : UserControl
{
    private static readonly Thickness DefaultDropZoneBorderThickness = new(1);
    private static readonly Thickness ActiveDropZoneBorderThickness = new(2);

    public ImportConversationsView()
    {
        InitializeComponent();
    }

    private void OnDragEnter(object sender, DragEventArgs e)
    {
        bool canDropFile = CanDropFile(e);
        SetDropZoneHighlight(canDropFile);
        SetDragEffects(e, canDropFile);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        bool canDropFile = CanDropFile(e);
        SetDropZoneHighlight(canDropFile);
        SetDragEffects(e, canDropFile);
    }

    private void OnDragLeave(object sender, DragEventArgs e)
    {
        ClearDropZoneHighlight();
        e.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs e)
    {
        ClearDropZoneHighlight();

        if (DataContext is not ImportConversationsViewModel viewModel)
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            await viewModel.HandleDroppedFileAsync(files[0]);
        }

        e.Handled = true;
    }

    private static bool CanDropFile(DragEventArgs e)
    {
        return e.Data.GetDataPresent(DataFormats.FileDrop);
    }

    private static void SetDragEffects(DragEventArgs e, bool canDropFile)
    {
        e.Effects = canDropFile
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void SetDropZoneHighlight(bool isActive)
    {
        DropZoneBorder.SetResourceReference(
            Border.BorderBrushProperty,
            isActive ? "IO.Brush.Accent" : "IO.Brush.PanelBorder");

        DropZoneBorder.BorderThickness = isActive
            ? ActiveDropZoneBorderThickness
            : DefaultDropZoneBorderThickness;
    }

    private void ClearDropZoneHighlight()
    {
        SetDropZoneHighlight(false);
    }
}
