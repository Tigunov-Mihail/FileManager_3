using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Xml.Serialization;
using Newtonsoft.Json;

// !!---ПОДСЧЁТ РАЗМЕРА ПАПОК КРАЙНЕ МЕДЛЕННЫЙ---!!

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        private string lastLoadedPath = "";
        private SaveFileDialog saveFileDialog;
        private OpenFileDialog openFileDialog;

        public Form1()
        {
            InitializeComponent();
            InitializeDataGridView();
            SetupForm();
            SetupDialogs();
        }

        private void SetupForm()
        {
            this.Text = "Файловый менеджер";
            this.Size = new Size(800, 580);
        }

        private void SetupDialogs()
        {
            saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "XML файлы (*.xml)|*.xml|JSON файлы (*.json)|*.json";
            saveFileDialog.FilterIndex = 1;
            saveFileDialog.RestoreDirectory = true;

            openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "XML файлы (*.xml)|*.xml|JSON файлы (*.json)|*.json";
            openFileDialog.FilterIndex = 1;
            openFileDialog.RestoreDirectory = true;
        }

        private void InitializeDataGridView()
        {
            // Настройка таблицы
            dataGridViewFiles.AutoGenerateColumns = false;
            dataGridViewFiles.AllowUserToAddRows = false;
            dataGridViewFiles.RowHeadersVisible = false;
            dataGridViewFiles.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            dataGridViewFiles.DefaultCellStyle.Font = new Font("Microsoft Sans Serif", 14);
            dataGridViewFiles.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft Sans Serif", 14);

            // Добавление колонок 
            AddColumn("Имя файла", "FileName", "FileName", 250);
            AddColumn("Дата изменения", "DateModified", "DateModified", 170);
            AddColumn("Тип", "Type", "Type", 130);
            AddColumn("Размер файла", "Size", "Size", 100);

            dataGridViewFiles.CellDoubleClick += DataGridViewFiles_CellDoubleClick;
        }

        private void AddColumn(string header, string propertyName, string columnName, int width)
        {
            DataGridViewColumn column = new DataGridViewTextBoxColumn();
            column.HeaderText = header;
            column.DataPropertyName = propertyName;
            column.Name = columnName;
            column.Width = width;
            dataGridViewFiles.Columns.Add(column);
        }

        private void LoadFiles()
        {
            try
            {
                string path = textBoxPath.Text.Trim();

                // Проверка на пустую строку
                if (string.IsNullOrWhiteSpace(path))
                {
                    MessageBox.Show("Путь не может быть пустым!", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Проверка на неправильный путь
                if (!Directory.Exists(path))
                {
                    MessageBox.Show("Указанный путь не существует!", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Проверка на повторную загрузку того же пути
                if (path.Equals(lastLoadedPath, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Информация о файлах уже выгружена!", "Информация",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Очистка предыдущих данных
                dataGridViewFiles.Rows.Clear();

                // Добавление строки возврата
                DirectoryInfo currentDir = new DirectoryInfo(path);
                if (currentDir.Parent != null)
                {
                    dataGridViewFiles.Rows.Add(
                        "...",
                        "",
                        "",
                        ""
                    );
                }

                // Добавляем поддиректории
                string[] directories = Directory.GetDirectories(path);
                foreach (string dir in directories)
                {
                    DirectoryInfo dirInfo = new DirectoryInfo(dir);

                    // Рассчитываем размер папки 
                    long directorySize = CalculateDirectorySize(dir);

                    dataGridViewFiles.Rows.Add(
                        dirInfo.Name,
                        dirInfo.LastWriteTime.ToString("dd.MM.yyyy HH:mm"),
                        "Папка",
                        FormatFileSize(directorySize)
                    );
                }

                // Добавляем файлы
                string[] files = Directory.GetFiles(path);
                foreach (string file in files)
                {
                    FileInfo fileInfo = new FileInfo(file);

                    // Добавление строки в таблицу
                    dataGridViewFiles.Rows.Add(
                        fileInfo.Name,
                        fileInfo.LastWriteTime.ToString("dd.MM.yyyy HH:mm"),
                        fileInfo.Extension.ToUpper(),
                        FormatFileSize(fileInfo.Length)
                    );
                }

                // Сохраняем путь как последний успешно загруженный
                lastLoadedPath = path;
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Нет доступа к указанной директории!", "Ошибка доступа",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Рассчёт размера папок
        private long CalculateDirectorySize(string directoryPath)
        {
            long size = 0;

            try
            {
                string[] files = Directory.GetFiles(directoryPath);
                foreach (string file in files)
                {
                    try
                    {
                        FileInfo fileInfo = new FileInfo(file);
                        size += fileInfo.Length;
                    }
                    catch
                    {
                        // Игнорируем файлы, к которым нет доступа
                    }
                }

                string[] subDirectories = Directory.GetDirectories(directoryPath);
                foreach (string dir in subDirectories)
                {
                    try
                    {
                        size += CalculateDirectorySize(dir);
                    }
                    catch
                    {
                        // Игнорируем директории, к которым нет доступа
                    }
                }
            }
            catch
            {
                // Ошибка доступа - 0
                return 0;
            }

            return size;
        }

        // Обработчик двойного клика по строке
        private void DataGridViewFiles_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return; // Кликнули по заголовку колонки

            // Получаем значения по индексам
            string fileName = dataGridViewFiles.Rows[e.RowIndex].Cells[0].Value?.ToString();
            string fileType = dataGridViewFiles.Rows[e.RowIndex].Cells[2].Value?.ToString();
            string currentPath = textBoxPath.Text.Trim();

            if (string.IsNullOrEmpty(fileName)) return;

            // Обработка клика на "..."
            if (fileName == "...")
            {
                DirectoryInfo currentDir = new DirectoryInfo(currentPath);
                if (currentDir.Parent != null)
                {
                    // Переходим в родительскую директорию
                    textBoxPath.Text = currentDir.Parent.FullName;
                    LoadFiles();
                }
                return;
            }

            if (fileType == "Папка" || fileType == "Наверх")
            {
                // Формируем новый путь
                string newPath = Path.Combine(currentPath, fileName);
                textBoxPath.Text = newPath;
                LoadFiles();
            }
        }

        private string FormatFileSize(long bytes)
        {
            if (bytes == 0) return "0 Б";

            string[] sizes = { "Б", "КБ", "МБ", "ГБ", "ТБ" };
            double len = bytes;
            int order = 0;

            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return $"{len:0.##} {sizes[order]}";
        }

        // Класс для сериализации данных таблицы
        [Serializable]
        public class TableData
        {
            public List<RowData> Rows { get; set; } = new List<RowData>();
            public string CurrentPath { get; set; }
            public DateTime SaveDate { get; set; }
        }

        [Serializable]
        public class RowData
        {
            public string FileName { get; set; }
            public string DateModified { get; set; }
            public string Type { get; set; }
            public string Size { get; set; }
        }

        // Сохранение данных в XML/JSON
        private void SaveDataToFile(string filePath)
        {
            try
            {
                var tableData = new TableData
                {
                    CurrentPath = textBoxPath.Text,
                    SaveDate = DateTime.Now
                };

                foreach (DataGridViewRow row in dataGridViewFiles.Rows)
                {
                    if (row.IsNewRow) continue; // Пропускаем пустую строку для добавления

                    var rowData = new RowData
                    {
                        FileName = row.Cells[0].Value?.ToString() ?? "",
                        DateModified = row.Cells[1].Value?.ToString() ?? "",
                        Type = row.Cells[2].Value?.ToString() ?? "",
                        Size = row.Cells[3].Value?.ToString() ?? ""
                    };
                    tableData.Rows.Add(rowData);
                }

                string extension = Path.GetExtension(filePath).ToLower();

                if (extension == ".xml")
                {
                    var serializer = new XmlSerializer(typeof(TableData));
                    using (var writer = new StreamWriter(filePath))
                    {
                        serializer.Serialize(writer, tableData);
                    }
                    MessageBox.Show($"Данные успешно сохранены в XML файл!\n{filePath}", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (extension == ".json")
                {
                    string json = JsonConvert.SerializeObject(tableData, Formatting.Indented);
                    File.WriteAllText(filePath, json);

                    MessageBox.Show($"Данные успешно сохранены в JSON файл!\n{filePath}", "Успех",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Загрузка данных из XML/JSON
        private void LoadDataFromFile(string filePath)
        {
            try
            {
                TableData tableData;
                string extension = Path.GetExtension(filePath).ToLower();

                if (extension == ".xml")
                {
                    var serializer = new XmlSerializer(typeof(TableData));
                    using (var reader = new StreamReader(filePath))
                    {
                        tableData = (TableData)serializer.Deserialize(reader);
                    }
                }
                else if (extension == ".json")
                {
                    string json = File.ReadAllText(filePath);
                    tableData = JsonConvert.DeserializeObject<TableData>(json);
                }
                else
                {
                    MessageBox.Show("Неподдерживаемый формат файла!", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Очищаем таблицу
                dataGridViewFiles.Rows.Clear();

                // Загружаем данные в таблицу
                foreach (var rowData in tableData.Rows)
                {
                    dataGridViewFiles.Rows.Add(
                        rowData.FileName,
                        rowData.DateModified,
                        rowData.Type,
                        rowData.Size
                    );
                }

                // Устанавливаем путь
                textBoxPath.Text = tableData.CurrentPath;
                lastLoadedPath = tableData.CurrentPath;

                MessageBox.Show($"Данные успешно загружены из {extension.ToUpper()} файла!\nСохранено: {tableData.SaveDate}",
                    "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке: {ex.Message}", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Обработчики кнопок сохранения и загрузки
        private void buttonSave_Click(object sender, EventArgs e)
        {
            if (dataGridViewFiles.Rows.Count == 0 ||
                (dataGridViewFiles.Rows.Count == 1 && dataGridViewFiles.Rows[0].IsNewRow))
            {
                MessageBox.Show("Нет данных для сохранения!", "Предупреждение",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Показываем диалог выбора формата и места сохранения
            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                SaveDataToFile(saveFileDialog.FileName);
            }
        }

        private void buttonLoad_Click(object sender, EventArgs e)
        {
            // Показываем диалог выбора файла
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                DialogResult result = MessageBox.Show(
                    "Текущие данные в таблице будут заменены. Продолжить?",
                    "Подтверждение",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    LoadDataFromFile(openFileDialog.FileName);
                }
            }
        }

        // Сброс последнего пути при изменении текста
        private void textBoxPath_TextChanged(object sender, EventArgs e)
        {
            lastLoadedPath = "";
        }

        private void textBoxPath_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                LoadFiles();
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void buttonApply_Click_1(object sender, EventArgs e)
        {
            LoadFiles();
        }

        private void buttonSave_Click_1(object sender, EventArgs e)
        {
            buttonSave_Click(sender, e);
        }

        private void buttonLoad_Click_1(object sender, EventArgs e)
        {
            buttonLoad_Click(sender, e);
        }
    }
}