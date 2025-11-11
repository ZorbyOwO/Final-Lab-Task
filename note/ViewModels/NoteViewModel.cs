using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using note.Models;

namespace note.ViewModels;

public class NoteViewModel : INotifyPropertyChanged
{
    private Note? _currentNote;
    private string _notesFilePath;
    private const string NotesFileName = "notes.json";

    public ObservableCollection<Note> Notes { get; }
    public ICommand NewNoteCommand { get; }
    public ICommand SaveNoteCommand { get; }
    public ICommand DeleteNoteCommand { get; }
    public ICommand LoadNoteCommand { get; }

    public Note? CurrentNote
    {
        get => _currentNote;
        set
        {
            if (_currentNote != value)
            {
                _currentNote = value;
                OnPropertyChanged();
            }
        }
    }

    public NoteViewModel()
    {
        Notes = new ObservableCollection<Note>();
        CurrentNote = new Note();
        _notesFilePath = Path.Combine(FileSystem.AppDataDirectory, NotesFileName);

        NewNoteCommand = new Command(NewNote);
        SaveNoteCommand = new Command(SaveNote);
        DeleteNoteCommand = new Command<Note>(DeleteNote);
        LoadNoteCommand = new Command<Note>(LoadNote);

        LoadNotes();
    }

    private void NewNote()
    {
        CurrentNote = new Note();
    }

    private void LoadNote(Note note)
    {
        if (note != null)
        {
            CurrentNote = new Note
            {
                Id = note.Id,
                Title = note.Title,
                Content = note.Content,
                CreatedDate = note.CreatedDate,
                ModifiedDate = note.ModifiedDate
            };
        }
    }

    private async void SaveNote()
    {
        if (CurrentNote == null || string.IsNullOrWhiteSpace(CurrentNote.Title))
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    if (Application.Current?.MainPage != null)
                        await Application.Current.MainPage.DisplayAlert("Error", "Please enter a title", "OK");
                });
            }
            catch { }
            return;
        }

        CurrentNote.ModifiedDate = DateTime.Now;

        var existingNote = Notes.FirstOrDefault(n => n.Id == CurrentNote.Id);
        if (existingNote == null)
        {
            Notes.Insert(0, CurrentNote);
        }
        else
        {
            var index = Notes.IndexOf(existingNote);
            Notes[index] = CurrentNote;
        }

        await SaveNotesToFile();
        CurrentNote = new Note();
    }

    private async void DeleteNote(Note note)
    {
        if (note != null)
        {
            bool result = false;
            try
            {
                result = await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    if (Application.Current?.MainPage != null)
                    {
                        return await Application.Current.MainPage.DisplayAlert(
                            "Delete Note",
                            "Are you sure you want to delete this note?",
                            "Yes",
                            "No");
                    }
                    return false;
                });
            }
            catch { }

            if (result)
            {
                Notes.Remove(note);
                await SaveNotesToFile();
            }
        }
    }

    private async Task SaveNotesToFile()
    {
        try
        {
            var json = System.Text.Json.JsonSerializer.Serialize(Notes.ToList());
            await File.WriteAllTextAsync(_notesFilePath, json);
        }
        catch (Exception ex)
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    if (Application.Current?.MainPage != null)
                        await Application.Current.MainPage.DisplayAlert("Error", $"Failed to save notes: {ex.Message}", "OK");
                });
            }
            catch { }
        }
    }

    private async void LoadNotes()
    {
        try
        {
            if (File.Exists(_notesFilePath))
            {
                var json = await File.ReadAllTextAsync(_notesFilePath);
                var notes = System.Text.Json.JsonSerializer.Deserialize<List<Note>>(json) ?? new List<Note>();

                Notes.Clear();
                foreach (var note in notes.OrderByDescending(n => n.ModifiedDate))
                {
                    Notes.Add(note);
                }
            }
        }
        catch (Exception ex)
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    if (Application.Current?.MainPage != null)
                        await Application.Current.MainPage.DisplayAlert("Error", $"Failed to load notes: {ex.Message}", "OK");
                });
            }
            catch { }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
