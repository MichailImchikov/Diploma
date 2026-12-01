using ClosedXML.Excel;
using System;
using System.IO;

namespace курсач_2._0
{
    public class ExcelManager
    {
        private readonly string _fileName;
        private readonly string _templatePath;
        private readonly string _outputFilePath;

        // Конструктор: принимает имя файла (например, "test.xlsx")
        public ExcelManager(string fileName)
        {
            _fileName = fileName + ".xlsx";

            // Пути считаются относительно папки с exe, а не от чужого рабочего стола.
            string baseDir = AppContext.BaseDirectory;

            // Путь к исходному файлу (шаблону). Если его нет — создаём пустую таблицу.
            _templatePath = Path.Combine(baseDir, "Сравнение.xlsx");

            // Путь к папке Results и конечному файлу
            string resultsFolder = Path.Combine(baseDir, "Results");
            Directory.CreateDirectory(resultsFolder); // создаём папку, если её нет

            _outputFilePath = Path.Combine(resultsFolder, _fileName);

            // Если файла нет в папке Results — копируем из шаблона (или создаём новый)
            if (!File.Exists(_outputFilePath))
            {
                if (File.Exists(_templatePath))
                {
                    File.Copy(_templatePath, _outputFilePath);
                    Console.WriteLine($"Файл {_fileName} создан как копия шаблона.");
                }
                else
                {
                    using var workbook = new XLWorkbook();
                    var sheet = workbook.Worksheets.Add("Лист1");
                    sheet.Cell(1, 1).Value = "Задача";
                    sheet.Cell(1, 4).Value = "Критерий";
                    sheet.Cell(1, 5).Value = "Время, с";
                    sheet.Cell(1, 6).Value = "Итераций";
                    workbook.SaveAs(_outputFilePath);
                    Console.WriteLine($"Шаблон не найден, создан новый файл {_outputFilePath}");
                }
            }
            else
            {
                Console.WriteLine($"Файл {_fileName} уже существует. Работаем с ним.");
            }
        }
        public void WriteCell(int row, int column, object value)
        {
            try
            {
                using var workbook = new XLWorkbook(_outputFilePath);
                var worksheet = workbook.Worksheet("Лист1");

                if (worksheet == null)
                    throw new Exception("Лист 'Лист1' не найден в файле.");
                if(value is int numberI) worksheet.Cell(row, column).Value = numberI;
                else if(value is float numberF) worksheet.Cell(row, column).Value = numberF;
                else if(value is double numberD) worksheet.Cell(row, column).Value = numberD;
                else if(value is string numberS) worksheet.Cell(row, column).Value = numberS;
                workbook.Save();

                Console.WriteLine($"Записано: строка {row}, столбец {column}, значение = {value}");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при записи в Excel: " + ex.Message);
            }
        }
    }
}