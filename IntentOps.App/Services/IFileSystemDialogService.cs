namespace IntentOps.App.Services;

public interface IFileSystemDialogService
{
    void OpenFolder(string folderPath);
    void OpenFile(string filePath);
}
