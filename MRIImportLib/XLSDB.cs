using MRILib.Models;
using System;
using System.Collections.Generic;
using CTSCore;
using System.IO;
using System.Text;
using ClosedXML.Excel;

namespace MRILib
{
    public class XLSDBResult
    {
        public bool LastActionSucessFul { get; set; }
        public string LastActionMessage { get; set; }
        public string MoreInfoMessage { get; set; }
        public string MoreInfoSource { get; set; }
        public List<IMRITable> XLSData = new List<IMRITable>();
    }

    public class XLSDB
    {
        MRILib.MRILog _logger;
        public bool LastActionSucessFul { get; set; }
        public string LastActionMessage { get; set; }
        public string MoreInfoMessage { get; set; }
        public string MoreInfoSource { get; set; }

        public XLSDB(MRILib.MRILog logger )
        {
            _logger = logger;
            _logger.Information("Creating MRIDB");
        }

        public XLSDBResult ReadImportFile(string filepath, IMRITable tableType)
        {
            _logger.Information("ReadImportFile()");
            LastActionSucessFul = true;
            XLSDBResult res = new XLSDBResult();
            List<IMRITable> ret = new List<IMRITable>();
            if (filepath.Right(4).ToLower() == "xlsx" || filepath.Right(3).ToLower() == "xls")
                ret = ReadXLSXFile(filepath, tableType);
            if (filepath.Right(3).ToLower() == "csv")
                ret = ReadCSVFile(filepath, tableType);
            res.XLSData = ret;
            res.LastActionMessage = LastActionMessage;
            res.LastActionSucessFul = LastActionSucessFul;
            res.MoreInfoMessage = MoreInfoMessage;
            res.MoreInfoSource = MoreInfoSource;
            return res;
        }

        private List<IMRITable> ReadCSVFile(string filepath, IMRITable tableType)
        {
            _logger.Information("ReadCSVFile()");

            bool status = true;
            List<IMRITable> list = new List<IMRITable>();
            List<string> FileText = new List<string>();
            Dictionary<int, string> heading = new Dictionary<int, string>();
            int row = 0;
            IMRITable csvrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
            try
            {
                FileText.Clear();
                FileText.AddRange(File.ReadLines(filepath));
            }
            catch (IOException ex)
            {
                LastActionSucessFul = false;
                LastActionMessage = $"Can't read {filepath}";
                MoreInfoSource = "MRIDB.ReadCSVFile()";
                MoreInfoMessage = ex.Message;
                status = false;
            }
            if (status)
            {
                try
                {
                    foreach (var line in FileText)
                    {
                        row++;
                        if (row > 1)
                            csvrow = (IMRITable)Activator.CreateInstance(tableType.GetType());

                        var ParsedLine = ParseCsv(line);
                        for (int i = 0; i < ParsedLine.Length; i++)
                        {
                            if (row == 1)
                                heading.Add(i, ParsedLine[i]);
                            else
                            {
                                csvrow.LineNumber = row;
                                csvrow.SetProperty(heading[i], ParsedLine[i]);
                            }
                        }
                        if (row > 1)
                        {

                            list.Add(csvrow);
                            csvrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
                        }
                    }
                }
                catch (IOException ex)
                {
                    LastActionSucessFul = false;
                    LastActionMessage = $"Can't read {filepath}";
                    MoreInfoSource = "MRIDB.ReadCSVFile()";
                    MoreInfoMessage = ex.Message;
                    status = false;
                }
            }

            return list;
        }

        private List<IMRITable> ReadXLSXFile(string filePath, IMRITable tableType)
        {
            
            _logger.Information($"ReadXLSXFile({filePath})");

            List<IMRITable> list = new List<IMRITable>();

            try
            {
                IMRITable xlsrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
                Dictionary<int, string> heading = new Dictionary<int, string>();

                using (FileStream file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var book = new XLWorkbook(file);
                    var sheet = book.Worksheet("IMPORT");
                    if (sheet == null)
                    {
                        sheet = book.Worksheet(1);
                    }


                    for (int row = 1; row <= sheet.LastRowUsed().RowNumber(); row++)
                    {
                        bool newrow = true;
                        for (int col = 0; col <= 500; col++)
                        {
                            //save the column headers
                            if (row == 1 && sheet.Row(row).Cell(col) != null && !sheet.Row(row).Cell(col).ToString().Trim().IsNullOrEmpty())
                            {
                                heading.Add(col, sheet.Row(row).Cell(col).ToString().Trim().ToUpper());
                            }

                            if (row > 1 && sheet.Row(row) != null && sheet.Row(row).Cell(col) != null && !sheet.Row(row).Cell(col).ToString().Trim().IsNullOrEmpty())
                            {
                                if (newrow)
                                {
                                    try
                                    {
                                        xlsrow.LineNumber = row + 1;
                                        xlsrow.SetProperty(heading[col], sheet.Row(row).Cell(col).ToString().Trim());
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.Information($"Cound not set field {heading[col]} to {sheet.Row(row).Cell(col).ToString().Trim()}.  Error={ex.Message}");
                                    }
                                }
                            }
                        }
                        if (row != 0)
                        {
                            list.Add(xlsrow);
                            xlsrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LastActionSucessFul = false;
                LastActionMessage = "Could not read file.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "XLSDB.ReadXLSXFile()";
            }
            return list;
        }

        public string[] ParseCsv(string csv)
        {
            char obscureCharacter = 'ᖳ';
            bool inquote = false;
            StringBuilder sb = new StringBuilder();
            for (int x = 0; x < csv.Length; x++)
            {
                if (csv.Substring(x, 1) == "\"")
                    inquote = !inquote;

                if (!inquote && csv.Substring(x, 1) == ",")
                    sb.Append(obscureCharacter);
                else
                  if (csv.Substring(x, 1) != "\"")
                    sb.Append(csv.Substring(x, 1));
            }
            var csvArray = sb.ToString().Split(obscureCharacter);

            return csvArray;
        }
    }
}
