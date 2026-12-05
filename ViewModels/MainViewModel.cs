using System.Collections.ObjectModel;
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

        public ObservableCollection<MacroModel> Macros { get; } = new();
        public ObservableCollection<MacroAction> CurrentActions { get; } = new();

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

            Status = "Готово";
        }

        // ---------- Запись ----------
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

        // ---------- Воспроизведение ----------
        private void Play()
        {
            _player.Play(new System.Collections.Generic.List<MacroAction>(CurrentActions));
            IsPlaying = true;
            Status = "Воспроизведение...";
        }

        private void StopPlay()
        {
            _player.Stop();
            IsPlaying = false;
            Status = "Готово";
        }

        // ---------- Файлы ----------
        private void Save()
        {
            var name = string.IsNullOrWhiteSpace(MacroName) ? "Без названия" : MacroName.Trim();

            var macro = SelectedMacro;
            if (macro == null)
            {
                macro = new MacroModel { Name = name };
                Macros.Add(macro);
            }
            macro.Name = name;
            macro.Actions = new System.Collections.Generic.List<MacroAction>(CurrentActions);
            SelectedMacro = macro;

            // Кирилл подставит реальное сохранение в файл; пока это внутренний список
            _fileService.Save(macro.Name + ".json", macro.Actions);
            Status = $"Макрос «{macro.Name}» сохранён";
        }

        private void Load()
        {
            // Кирилл: здесь будет выбор файла через OpenFileDialog
            // var path = ...; var actions = _fileService.Load(path);
            // Пока демонстрация:
            Status = "Загрузка (заглушка) — подключить MacroFileService.Load";
        }

        // ---------- Список макросов ----------
        private void NewMacro()
        {
            var name = string.IsNullOrWhiteSpace(MacroName) ? $"Макрос {Macros.Count + 1}" : MacroName.Trim();
            var m = new MacroModel { Name = name };
            Macros.Add(m);
            SelectedMacro = m;
            CurrentActions.Clear();
            Status = $"Создан макрос «{name}»";
        }

        private void DeleteMacro()
        {
            if (SelectedMacro == null) return;
            var n = SelectedMacro.Name;
            Macros.Remove(SelectedMacro);
            CurrentActions.Clear();
            SelectedMacro = null;
            Status = $"Удалён макрос «{n}»";
        }

        private void RefreshCommands()
        {
            CommandManager.InvalidateRequerySuggested();
        }
    }
}