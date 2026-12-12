using MRILib.Models;
using System;
using System.Collections.Generic;
using CTSCore;
using System.IO;
using System.Text;
using ClosedXML.Excel;
using Serilog.Core;
using Serilog.Context;

namespace MRILib
{
    public class XLSDB2Result
    {
        public bool LastActionSucessFul { get; set; }
        public string LastActionMessage { get; set; }
        public string MoreInfoMessage { get; set; }
        public string MoreInfoSource { get; set; }
        public List<IMRITable> XLSData = new List<IMRITable>();
        public int startRow;
    }
    public class XLSDB2
    {
        public bool LastActionSucessFul { get; set; }
        public string LastActionMessage { get; set; }
        public string MoreInfoMessage { get; set; }
        public string MoreInfoSource { get; set; }

        public XLSDB2(string Session)
        {
            LogContext.PushProperty("Sssion", Session);
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Creating MRIDB");
        }

        public XLSDB2Result ReadImportFile(string filepath, IMRITable tableType)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Reading Import File");
            LastActionSucessFul = true;
            XLSDB2Result res = new XLSDB2Result();
            //List<IMRITable> ret = new List<IMRITable>();
            XLSResult ret = new XLSResult();
            int startRow;
            if (filepath.Right(4).ToLower() == "xlsx" || filepath.Right(3).ToLower() == "xls")
                ret = ReadXLSXFile(filepath, tableType);
            //if (filepath.Right(3).ToLower() == "csv")
            //    ret = ReadCSVFile(filepath, tableType);
            res.XLSData = ret.dataList;
            res.startRow = ret.startRow;
            res.LastActionMessage = LastActionMessage;
            res.LastActionSucessFul = LastActionSucessFul;
            res.MoreInfoMessage = MoreInfoMessage;
            res.MoreInfoSource = MoreInfoSource;
            return res;
        }
        public XLSDB2Result ReadImportFile2(string filepath, IMRITable tableType, int startRow)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Reading Import File");
            LastActionSucessFul = true;
            XLSDB2Result res = new XLSDB2Result();
            //List<IMRITable> ret = new List<IMRITable>();
            XLSResult ret = new XLSResult();
            if (filepath.Right(4).ToLower() == "xlsx" || filepath.Right(3).ToLower() == "xls")
                ret = ReadXLSXFile2(filepath, tableType,startRow);
            //if (filepath.Right(3).ToLower() == "csv")
            //    ret = ReadCSVFile(filepath, tableType);
            res.XLSData = ret.dataList;
            res.startRow = ret.startRow;
            res.LastActionMessage = LastActionMessage;
            res.LastActionSucessFul = LastActionSucessFul;
            res.MoreInfoMessage = MoreInfoMessage;
            res.MoreInfoSource = MoreInfoSource;
            return res;
        }


        private XLSResult ReadXLSXFile(string filePath, IMRITable tableType)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information($"ReadXLSXFile({filePath})");

            XLSResult list=new XLSResult();

            try
            {
                IMRITable xlsrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
                Dictionary<int, string> heading = new Dictionary<int, string>();

                using (FileStream file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var book = new XLWorkbook(file);
                    var sheet = book.Worksheet(1);
                    bool isEntity = true;
                    int bankHdrRow=1;

                    if (sheet == null)
                    {
                        sheet = book.Worksheet(1);
                        
                    }


                    for (int row = 18; row <= sheet.LastRowUsed().RowNumber(); row++)
                    {
                        bool newrow = true;
                        for (int col = 2; col <= 8; col++)
                        {

                            if(sheet.Row(row).Cell(col).Value.ToString()== "")
                            {
                                isEntity = false;
                                bankHdrRow = row + 1;
                                list.startRow = row;
                                break;
                            }
                            if (sheet.Row(row).Cell(col).Value.ToString() == "Bank Accounts")
                            {                         
                                isEntity = false;
                                bankHdrRow = row;
                                break;
                            }

                            //save the column headers
                            if (row == 18 && sheet.Row(row).Cell(col) != null && !sheet.Row(row).Cell(col).Value.ToString().Trim().IsNullOrEmpty() && isEntity==true)
                            {
                                heading.Add(col, sheet.Row(row).Cell(col).Value.ToString().Trim().ToUpper());
                            }

                            if (row > 18 && sheet.Row(row) != null && sheet.Row(row).Cell(col) != null && !sheet.Row(row).Cell(col).Value.ToString().Trim().IsNullOrEmpty() && isEntity == true)
                            {
                                if (newrow)
                                {
                                    try
                                    {
                                        xlsrow.LineNumber = row;
                                        xlsrow.SetProperty(heading[col], sheet.Row(row).Cell(col).Value.ToString(), row, col);
                                    }
                                    catch (Exception ex)
                                    {
                                        Serilog.Log.Information($"Cound not set field {heading[col]} to {sheet.Row(row).Cell(col).ToString().Trim()}.  Error={ex.Message}");
                                    }
                                }
                            }
                        }
                        if (row != 18 && isEntity == true)
                        {
                            list.dataList.Add(xlsrow);
                            xlsrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
                        }
                        if(isEntity == false)
                        {
                            
                            break;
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
                Serilog.Log.Error(ex.Message);
            }
            return list;
        }

        private XLSResult ReadXLSXFile2(string filePath, IMRITable tableType, int startRow)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information($"ReadXLSXFile({filePath})");

            XLSResult list = new XLSResult();

            try
            {
                IMRITable xlsrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
                Dictionary<int, string> heading = new Dictionary<int, string>();

                using (FileStream file = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var book = new XLWorkbook(file);
                    var sheet = book.Worksheet(1);
                    bool isEntity = true;
                    int bankHdrRow = 1;

                    if (sheet == null)
                    {
                        sheet = book.Worksheet(1);

                    }


                    for (int row = startRow; row <= sheet.LastRowUsed().RowNumber(); row++)
                    {
                        bool newrow = true;
                        for (int col = 2; col <= 8; col++)
                        {

                            if (sheet.Row(row).Cell(col).Value.ToString() == "")
                            {
                                isEntity = false;
                                bankHdrRow = row + 1;
                                break;
                            }
                            if (sheet.Row(row).Cell(col).Value.ToString() == "Bank Accounts")
                            {
                                isEntity = false;
                                bankHdrRow = row;
                                break;
                            }

                            //save the column headers
                            if (row == startRow && sheet.Row(row).Cell(col) != null && !sheet.Row(row).Cell(col).Value.ToString().Trim().IsNullOrEmpty() && isEntity == true)
                            {
                                heading.Add(col, sheet.Row(row).Cell(col).Value.ToString().Trim().ToUpper());
                            }

                            if (row > startRow && sheet.Row(row) != null && sheet.Row(row).Cell(col) != null && !sheet.Row(row).Cell(col).Value.ToString().Trim().IsNullOrEmpty() && isEntity == true)
                            {
                                if (newrow)
                                {
                                    try
                                    {
                                        xlsrow.LineNumber = row;
                                        xlsrow.SetProperty(heading[col], sheet.Row(row).Cell(col).Value.ToString(), row, col);
                                    }
                                    catch (Exception ex)
                                    {
                                        Serilog.Log.Information($"Cound not set field {heading[col]} to {sheet.Row(row).Cell(col).ToString().Trim()}.  Error={ex.Message}");
                                    }
                                }
                            }
                        }
                        if (row != startRow && isEntity == true)
                        {
                            list.dataList.Add(xlsrow);
                            xlsrow = (IMRITable)Activator.CreateInstance(tableType.GetType());
                        }
                        if (isEntity == false)
                        {
                            break;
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
                Serilog.Log.Error(ex.Message);
            }
            return list;
        }

        public string[] ParseCsv(string csv)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Parsing " + csv);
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
