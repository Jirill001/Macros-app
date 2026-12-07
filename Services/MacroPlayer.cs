using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MacrosApp.Models;

namespace MacrosApp.Services
{
    public class MacroPlayer
    {
        private CancellationTokenSource? _cts;
        public bool IsPlaying { get; private set; }

        public async Task PlayAsync(List<MacroAction> actions)
        {
            if (IsPlaying || actions.Count == 0) return;

            IsPlaying = true;
            _cts = new CancellationTokenSource();

            try
            {
                foreach (var action in actions)
                {
                    if (_cts.Token.IsCancellationRequested) break;

                    // Задержка перед действием
                    await Task.Delay(action.DelayMs, _cts.Token);

                    // TODO: Здесь должен быть вызов системных API для эмуляции нажатий (SendInput)
                    // Пока для тестов можно выводить в консоль или лог:
                    Console.WriteLine($"Воспроизведение: {action.Type} - {action.Code}");
                }
            }
            catch (TaskCanceledException)
            {
                // Воспроизведение остановлено пользователем
            }
            finally
            {
                IsPlaying = false;
            }
        }

        public void Stop()
        {
            _cts?.Cancel();
            IsPlaying = false;
        }
    }
}