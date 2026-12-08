using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using MacrosApp.Helpers;
using MacrosApp.Models;
using MacrosApp.Services;

namespace MacrosApp.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private readonly MacroRecorder _recorder = new();
        private readonly MacroPlayer _player = new();
        private readonly MacroFileService _fileService = new();

        // Коллекция всех макросов
        public ObservableCollection<MacroModel> Macros { get; } = new();

        // Коллекция ОТФИЛЬТРОВАННЫХ макросов (её выводим на экран)
        public ObservableCollection<MacroModel> FilteredMacros { get; } = new();

        public ObservableCollection<MacroAction> CurrentActions { get; } = new();

        // Свойства для поиска и сортировки
        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set { if (SetProperty(ref _searchText, value)) ApplyFilterAndSort(); }
        }

        private string _selectedSort = "По дате (новые)";
        public string SelectedSort
        {
            get => _selectedSort;
            set { if (SetProperty(ref _selectedSort, value)) ApplyFilterAndSort(); }
        }

        public List<string> SortOptions { get; } = new()
        {
            "По дате (новые)",
            "По дате (старые)",
            "По алфавиту (А-Я)",
            "По алфавиту (Я-А)"
        };

        private MacroModel? _selectedMacro;
        public MacroModel? SelectedMacro
        {
            get => _selectedMacro;
            set
            {
                if (SetProperty(ref _selectedMacro, value))
                {
                    CurrentActions.Clear();
                    if (value != null)
                        foreach (var a in value.Actions) CurrentActions.Add(a);
                    MacroName = value?.Name ?? string.Empty;
                    RefreshCommands();
                }
            }
        }

        private string _macroName = string.Empty;
        public string MacroName
        {
            get => _macroName;
            set => SetProperty(ref _macroName, value);
        }

        private string _status = "Готово";
        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        private bool _isRecording;
        public bool IsRecording
        {
            get => _isRecording;
            set { if (SetProperty(ref _isRecording, value)) RefreshCommands(); }
        }

        private bool _isPlaying;
        public bool IsPlaying
        {
            get => _isPlaying;
            set { if (SetProperty(ref _isPlaying, value)) RefreshCommands(); }
        }

        private bool _isLoopEnabled;
        public bool IsLoopEnabled
        {
            get => _isLoopEnabled;
            set => SetProperty(ref _isLoopEnabled, value);
        }
        private string _loopCountText = string.Empty;
        public string LoopCountText
        {
            get => _loopCountText;
            set => SetProperty(ref _loopCountText, value);
        }

        public ICommand StartRecordingCommand { get; }
        public ICommand StopRecordingCommand { get; }
        public ICommand PlayCommand { get; }
        public ICommand StopPlayCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand LoadCommand { get; }
        public ICommand NewMacroCommand { get; }
        public ICommand DeleteMacroCommand { get; }
        public ICommand RenameMacroCommand { get; }

        public MainViewModel()
        {
            StartRecordingCommand = new RelayCommand(_ => StartRecording(), _ => !IsRecording);
            StopRecordingCommand = new RelayCommand(_ => StopRecording(), _ => IsRecording);
            PlayCommand = new RelayCommand(_ => Play(), _ => !IsPlaying && CurrentActions.Count > 0);
            StopPlayCommand = new RelayCommand(_ => StopPlay(), _ => IsPlaying);
            SaveCommand = new RelayCommand(_ => Save(), _ => CurrentActions.Count > 0);
            LoadCommand = new RelayCommand(_ => Load());
            NewMacroCommand = new RelayCommand(_ => NewMacro());
            DeleteMacroCommand = new RelayCommand(_ => DeleteMacro(), _ => SelectedMacro != null);
            RenameMacroCommand = new RelayCommand(_ => RenameMacro(), _ => SelectedMacro != null);

            _recorder.RecordingStopped += OnRecordingStopped;

            ApplyFilterAndSort();
            Status = "Готово";
        }

        private void StartRecording()
        {
            _recorder.Start();
            IsRecording = _recorder.IsRecording;
            Status = "Идёт запись...";
        }

        private void StopRecording()
        {
            var actions = _recorder.Stop();
            IsRecording = false;

            CurrentActions.Clear();
            foreach (var a in actions) CurrentActions.Add(a);

            Status = $"Запись остановлена. Действий: {actions.Count}";
        }

        private void OnRecordingStopped(List<MacroAction> actions)
        {
            IsRecording = false;
            CurrentActions.Clear();
            foreach (var a in actions) CurrentActions.Add(a);
            Status = $"Запись остановлена (F8). Действий: {actions.Count}";
        }

        private async void Play()
        {
            IsPlaying = true;
            var actionsToPlay = new List<MacroAction>(CurrentActions);

            int maxIterations = 1;

            if (IsLoopEnabled)
            {
                if (string.IsNullOrWhiteSpace(LoopCountText))
                {
                    maxIterations = 0;
                }
                else if (int.TryParse(LoopCountText, out int count) && count > 0)
                {
                    maxIterations = count;
                }
                else
                {
                    maxIterations = 0;
                }
            }

            int currentIteration = 0;

            try
            {
                do
                {
                    if (!IsPlaying) break;

                    currentIteration++;

                    if (IsLoopEnabled)
                    {
                        Status = maxIterations == 0
                            ? $"Воспроизведение (Цикл {currentIteration}, бесконечно)..."
                            : $"Воспроизведение (Цикл {currentIteration} из {maxIterations})...";
                    }
                    else
                    {
                        Status = "Воспроизведение...";
                    }

                    await _player.PlayAsync(actionsToPlay);
                }
                while (IsPlaying && (maxIterations == 0 || currentIteration < maxIterations));
            }
            finally
            {
                IsPlaying = false;
                Status = "Готово";
            }
        }

        private void StopPlay()
        {
            _player.Stop();
            IsPlaying = false;
            Status = "Готово";
        }

        private void RenameMacro()
        {
            if (SelectedMacro == null) return;

            var newName = (MacroName ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(newName))
            {
                Status = "Имя макроса не может быть пустым";
                return;
            }

            if (Macros.Any(m => m != SelectedMacro &&
                                string.Equals(m.Name, newName, StringComparison.OrdinalIgnoreCase)))
            {
                Status = $"Макрос с именем «{newName}» уже существует";
                return;
            }

            var oldName = SelectedMacro.Name;
            if (oldName == newName) return;

            SelectedMacro.Name = newName;
            ApplyFilterAndSort(); // Обновляем список, если имя изменилось
            Status = $"Макрос «{oldName}» переименован в «{newName}»";
        }

        private void Save()
        {
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Macro JSON (*.json)|*.json",
                FileName = string.IsNullOrWhiteSpace(MacroName) ? "macro" : MacroName
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    _fileService.Save(dialog.FileName, new List<MacroAction>(CurrentActions));
                    Status = $"Сохранено в {dialog.FileName}";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка сохранения: {ex.Message}");
                }
            }
        }

        private void Load()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Macro JSON (*.json)|*.json"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    var actions = _fileService.Load(dialog.FileName);
                    if (actions.Count == 0)
                    {
                        Status = "Файл пуст или не содержит действий";
                        return;
                    }

                    string baseName = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);

                    var existing = Macros.FirstOrDefault(m =>
                        string.Equals(m.Name, baseName, StringComparison.OrdinalIgnoreCase));

                    MacroModel loadedMacro;

                    if (existing != null)
                    {
                        existing.Actions = actions;
                        existing.CreatedAt = DateTime.Now;
                        loadedMacro = existing;
                        Status = $"Макрос «{baseName}» обновлён (загружено {actions.Count} действий)";
                    }
                    else
                    {
                        loadedMacro = new MacroModel
                        {
                            Name = baseName,
                            Actions = actions,
                            CreatedAt = DateTime.Now
                        };
                        Macros.Add(loadedMacro);
                        Status = $"Загружен новый макрос «{baseName}» ({actions.Count} действий)";
                    }

                    ApplyFilterAndSort();
                    SelectedMacro = loadedMacro;

                    RefreshCommands();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки: {ex.Message}");
                }
            }
        }

        private void NewMacro()
        {
            var name = string.IsNullOrWhiteSpace(MacroName) ? $"Макрос {Macros.Count + 1}" : MacroName.Trim();
            var m = new MacroModel { Name = name, CreatedAt = DateTime.Now };
            Macros.Add(m);
            ApplyFilterAndSort();
            SelectedMacro = m;
            CurrentActions.Clear();
            Status = $"Создан макрос «{name}»";
        }

        private void DeleteMacro()
        {
            if (SelectedMacro == null) return;
            var n = SelectedMacro.Name;
            Macros.Remove(SelectedMacro);
            ApplyFilterAndSort();
            CurrentActions.Clear();
            SelectedMacro = null;
            Status = $"Удалён макрос «{n}»";
        }

        // НОВОЕ: Логика фильтрации и сортировки
        public void ApplyFilterAndSort()
        {
            var query = Macros.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                query = query.Where(m => m.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
            }

            query = SelectedSort switch
            {
                "По дате (новые)" => query.OrderByDescending(m => m.CreatedAt),
                "По дате (старые)" => query.OrderBy(m => m.CreatedAt),
                "По алфавиту (А-Я)" => query.OrderBy(m => m.Name),
                "По алфавиту (Я-А)" => query.OrderByDescending(m => m.Name),
                _ => query
            };

            FilteredMacros.Clear();
            foreach (var item in query)
            {
                FilteredMacros.Add(item);
            }
        }

        private void RefreshCommands()
        {
            CommandManager.InvalidateRequerySuggested();
        }
    }
}