// MainWindow.xaml.cs
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace FileAccessApp
{
    public partial class MainWindow : Window
    {
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(3, 3);
        private readonly ReaderWriterLockSlim _rwLock = new ReaderWriterLockSlim();
        private readonly ObservableCollection<string> _logs = new ObservableCollection<string>();
        private const string FilePath = "data.txt";

        public MainWindow()
        {
            InitializeComponent();
            logListBox.ItemsSource = _logs;

            // Create file if it doesn't exist
            if (!File.Exists(FilePath))
            {
                File.Create(FilePath).Dispose();
            }
        }

        private void StartTasks_Click(object sender, RoutedEventArgs e)
        {
            for (int i = 1; i <= 5; i++)
            {
                int taskId = i;
                Task.Run(() => PerformWriteOperationAsync(taskId));
            }
            AddLog("Started 5 background tasks.");
        }

        private async Task PerformWriteOperationAsync(int taskId)
        {
            AddLog($"Task {taskId}: Waiting for semaphore...");
            await _semaphore.WaitAsync();
            AddLog($"Task {taskId}: Acquired semaphore.");

            try
            {
                _rwLock.EnterReadLock();
                AddLog($"Task {taskId}: Acquired read lock, starting write operation...");

                // Simulate a long-running write operation
                await Task.Delay(5000); // 5 seconds delay to demonstrate concurrency and locking

                File.AppendAllText(FilePath, $"Data written by task {taskId} at {DateTime.Now}\n");
                AddLog($"Task {taskId}: Write completed.");
            }
            finally
            {
                _rwLock.ExitReadLock();
                _semaphore.Release();
                AddLog($"Task {taskId}: Released locks.");
            }
        }

        private void ClearFile_Click(object sender, RoutedEventArgs e)
        {
            AddLog("Attempting to clear file...");
            _rwLock.EnterWriteLock();
            try
            {
                AddLog("Acquired write lock, clearing file.");
                File.WriteAllText(FilePath, string.Empty);
                AddLog("File cleared.");
            }
            finally
            {
                _rwLock.ExitWriteLock();
            }
        }

        private void AddLog(string message)
        {
            Dispatcher.Invoke(() => _logs.Add($"{DateTime.Now:HH:mm:ss}: {message}"));
        }
    }
}