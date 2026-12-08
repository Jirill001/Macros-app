using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using MacrosApp.Helpers;
using MacrosApp.Models;
using MacrosApp.Services;

namespace MacrosApp.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        private readonly MacroRecorder _recorder = new MacroRecorder();
        private readonly MacroPlayer _player = new MacroPlayer();
        private readonly MacroFileService _fileService = new MacroFileService();

        public ObservableCollection<MacroModel> Macros { get; } = new ObservableCollection<MacroModel>();
        public ObservableCollection<MacroModel> FilteredMacros { get; } = new ObservableCollection<MacroModel>();
        public ObservableCollection<MacroAction> CurrentActions { get; } = new ObservableCollection<MacroAction>();

        public List<string> SortOptions { get; } = new List<string>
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
                    {
                        foreach (var a in value.Actions)
                            CurrentActions.Add(a);
                    }
                    RefreshCommands();
                }
            }
        }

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

        public ICommand StartRecordingCommand { get; }
        public ICommand StopRecordingCommand { get; }
        public ICommand PlayCommand { get; }
        public ICommand StopPlayCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand LoadCommand { get; }
        public ICommand NewMacroCommand { get; }
        public ICommand DeleteMacroCommand { get; }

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

            ApplyFilterAndSort();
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

        private void Play()
        {
            var listToPlay = new List<MacroAction>(CurrentActions);

            // Передаем флаг цикла, если Кирилл это поддерживает
            // _player.Play(listToPlay, IsLoopEnabled); 

            _player.Play(listToPlay);
            IsPlaying = true;

            Status = IsLoopEnabled ? "Воспроизведение (Цикл)..." : "Воспроизведение...";
        }

        private void StopPlay()
        {
            _player.Stop();
            IsPlaying = false;
            Status = "Готово";
        }

        private void Save()
        {
            var name = string.IsNullOrWhiteSpace(MacroName) ? "Без названия" : MacroName.Trim();

            var macro = SelectedMacro;
            if (macro == null)
            {
                macro = new MacroModel { Name = name, CreatedAt = System.DateTime.Now };
                Macros.Add(macro);
            }
            macro.Name = name;
            macro.Actions = new List<MacroAction>(CurrentActions);
            SelectedMacro = macro;

            _fileService.Save(macro.Name + ".json", macro.Actions);
            ApplyFilterAndSort();
            Status = $"Макрос «{macro.Name}» сохранён";
        }

        private void Load()
        {
            Status = "Загрузка (заглушка) — подключить MacroFileService.Load";
        }

        private void NewMacro()
        {
            var name = string.IsNullOrWhiteSpace(MacroName) ? $"Макрос {Macros.Count + 1}" : MacroName.Trim();
            var m = new MacroModel { Name = name, CreatedAt = System.DateTime.Now };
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

        public void ApplyFilterAndSort()
        {
            var query = Macros.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                query = query.Where(m => m.Name.Contains(SearchText, System.StringComparison.OrdinalIgnoreCase));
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