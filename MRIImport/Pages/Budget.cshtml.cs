using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CTSCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using MRIImport.Models;
using MRILib;
using MRILib.Models;
using Serilog;
using Serilog.Context;

namespace MRIImport.Pages
{
    public class BudgetModel : ViewModel
    {

        List<MRIEntity> _EntitiyList = new List<MRIEntity>();
        List<MRIBudgetType> _BudTypeList = new List<MRIBudgetType>();
        List<MRIGLAccount> _AccountList = new List<MRIGLAccount>();
        List<MRIDepartment> _DepartmentList = new List<MRIDepartment>();
        List<MRIBasis> _BasisList = new List<MRIBasis>();
        List<MRIBudget> _BudgetList = new List<MRIBudget>();
        Serilog.ILogger _logger;
        MRIDB _MRIDB;
        XLSDB _XLSDB;
        XLSDBResult XLSDBData;
        private string ConnectionString { get; set; }
        private string _ImportFileFullPath { get; set; }
        private IConfiguration Configuration { get; set; }

        public BudgetModel(IConfiguration configuration)
        {
            Configuration = configuration;
            ConnectionString = "";

            _logger = new LoggerConfiguration()
            .WriteTo.File("/Logs/log.txt")
            .Enrich.FromLogContext()
            .CreateLogger();

            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            _logger.Information("Creating BudgetModel");

        }

        public void OnGet()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Db = Request.Query["db"].ToString();
            UserId = Request.Query["UserId"].ToString();
            _logger.Information("Onget()   query={r}   DB={d}    UserId={u}", Request.QueryString, Db, UserId);

            ServerInfo = $"{System.Net.Dns.GetHostName()}";
        }

        public void OnPost()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            _logger.Information("Entering OnPost()");
            System.IO.File.AppendAllText("log.txt", "Entering OnPost()" + Environment.NewLine);
            bool status = true;
            bool updateBudget = Request.Form["updateBudget"] == "on" ? true : false;
            var stopwatch = new Stopwatch();
            int RowCount = 0;
            var logfile = @"Logs\logs.txt";

            ErrorLog = new List<ErrorLog>();
            
            ServerInfo = $"{System.Net.Dns.GetHostName()}";

            _logger.Information("Entering OnPost()");
            System.IO.File.AppendAllText(logfile, "Entering OnPost()" + Environment.NewLine);


            stopwatch.Start();
            try
            {
                Db = Request.Query["db"].ToString();
                ConnectionString = Configuration.GetConnectionString(Db);
                if (ConnectionString == "" || ConnectionString == null)
                    ConnectionString = Configuration.GetConnectionString("DEFAULT");
                UserId = Request.Query["UserId"].ToString();

                _logger.Information("Onget()   query={r}   DB={d}    UserId={u}", Request.QueryString, Db, UserId);
                System.IO.File.AppendAllText(logfile, "getting variables" + Environment.NewLine);
            }
            catch (Exception ex)
            {
                _logger.Error("Error getting connection info {ex}", ex);
                ErrorMessage = "Error getting connection info";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;

            }

            System.IO.File.AppendAllText(logfile, "saving file" + Environment.NewLine);
            status = SaveFile();

            _logger.Information("Entering OnPost()");


            System.IO.File.AppendAllText(logfile, "creating MRIDB" + Environment.NewLine);
            try
            {
                _MRIDB = new MRIDB(ConnectionString, _logger);
            }
            catch (Exception ex)
            {
                _logger.Error("Error creating MRIDB()", ex);
                ErrorMessage = "Error creating MRIDB()";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;

            }

            System.IO.File.AppendAllText(logfile, "creating XLSDB" + Environment.NewLine);
            try
            {
                _XLSDB = new XLSDB(_logger);
            }
            catch (Exception ex)
            {
                _logger.Error("Error creating XLSDB()", ex);
                ErrorMessage = "Error creating XLSDB()";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
            }

            System.IO.File.AppendAllText(logfile, "Importing" + Environment.NewLine);
            if (status)
            {
                try
                {
                    _BudgetList.Clear();
                    XLSDBData = _XLSDB.ReadImportFile(_ImportFileFullPath, new MRIBudget());
                    if (!XLSDBData.LastActionSucessFul)
                    {
                        ErrorMessage = XLSDBData.LastActionMessage;
                        MoreInfoSource = XLSDBData.MoreInfoSource;
                        MoreInfoMessage = XLSDBData.MoreInfoMessage;
                        status = false;
                    }
                }
                catch (Exception ex)
                {
                    ErrorMessage = "Error saving the file.";
                    MoreInfoMessage = ex.Message;
                    MoreInfoSource = "OnPost()";
                    status = false;
                }
            }

            System.IO.File.AppendAllText(logfile, "validating" + Environment.NewLine);
            try
            {
                if (status)
                {
                    foreach (var i in XLSDBData.XLSData)
                    {
                        RowCount++;
                        _BudgetList.Add((MRIBudget)i);
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error converting to MRIBudget().";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
            }

            try
            {
                if (status)
                {
                    _EntitiyList = _MRIDB.GetMRIEntityList();
                    status = _MRIDB.LastActionSucessFul;
                    if (!status)
                    {
                        ErrorMessage = _MRIDB.LastActionMessage;
                        MoreInfoSource = _MRIDB.MoreInfoSource;
                        MoreInfoMessage = _MRIDB.MoreInfoMessage;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error getting entities";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
            }

            try
            {
                if (status)
                {
                    _AccountList = _MRIDB.GetMRIAccountList();
                    status = _MRIDB.LastActionSucessFul;
                    if (!status)
                    {
                        ErrorMessage = _MRIDB.LastActionMessage;
                        MoreInfoSource = _MRIDB.MoreInfoSource;
                        MoreInfoMessage = _MRIDB.MoreInfoMessage;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error getting gl accounts.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
            }

            try
            {
                if (status)
                {
                    _BudTypeList = _MRIDB.GetMRIBudgetTypeList();
                    status = _MRIDB.LastActionSucessFul;
                    if (!status)
                    {
                        ErrorMessage = _MRIDB.LastActionMessage;
                        MoreInfoSource = _MRIDB.MoreInfoSource;
                        MoreInfoMessage = _MRIDB.MoreInfoMessage;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error getting jobs.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
            }


            try
            {
                if (status)
                {
                    _DepartmentList = _MRIDB.GetMRIDepartmentList();
                    status = _MRIDB.LastActionSucessFul;
                    if (!status)
                    {
                        ErrorMessage = _MRIDB.LastActionMessage;
                        MoreInfoSource = _MRIDB.MoreInfoSource;
                        MoreInfoMessage = _MRIDB.MoreInfoMessage;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error getting departments.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
            }


            try
            {
                if (status)
                {
                    _BasisList = _MRIDB.GetMRIBasisList();
                    status = _MRIDB.LastActionSucessFul;
                    if (!status)
                    {
                        ErrorMessage = _MRIDB.LastActionMessage;
                        MoreInfoSource = _MRIDB.MoreInfoSource;
                        MoreInfoMessage = _MRIDB.MoreInfoMessage;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error getting basis.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
            }

            if (status)
            {
                //Validate fields
                foreach (var j in _BudgetList)
                {
                    //check for valid account number
                    if (_AccountList.Where(a => a.ACCTNUM == j.ACCTNUM).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Account Number {j.ACCTNUM} is invalid or not active." });
                        status = false;
                    }

                    //check for valid entity
                    if (_EntitiyList.Where(a => a.ENTITYID == j.ENTITYID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Entity {j.ENTITYID} is invalid or not active." });
                        status = false;
                    }

                    //check for valid Budget Type
                    if (_BudTypeList.Where(a => a.BUDTYPE == j.BUDTYPE).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Budget Type {j.BUDTYPE} is invalid or not active." });
                        status = false;
                    }

                    //check for valid department
                    if (_DepartmentList.Where(a => a.DEPARTMENT == j.DEPARTMENT).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Department {j.DEPARTMENT} is invalid or not active." });
                        status = false;
                    }

                    //check for valid basis
                    if (_BasisList.Where(a => a.BASIS == j.BASIS && j.BASIS != "B").Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Basis {j.BASIS} is invalid or not active." });
                        status = false;
                    }

                    //check for valid amount
                    if (j.ACTIVITY.IsNullOrEmpty() || !j.ACTIVITY.IsNumeric())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Budget Amount" });
                        status = false;
                    }

                    //check for valid period
                    var datetest = j.PERIOD.Right(2) + "/01/" + j.PERIOD.Left(4);
                    if (j.PERIOD.IsNullOrEmpty() || !datetest.IsDate())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Period" });
                        status = false;
                    }

                    //check for valid LOCKED
                    if (!j.LOCKED.IsNullOrEmpty())
                    {
                        if (j.LOCKED.ToUpper() != "N" && j.LOCKED.ToUpper() != "Y")
                        {
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"LOCKED can only be Y/N" });
                            status = false;
                        }
                    }

                }

                if (status)
                {
                    status = _MRIDB.UploadBudget(_BudgetList, UserId, updateBudget);
                    stopwatch.Stop();
                    if (status)
                    {
                        StatusMessage = _MRIDB.LastActionMessage;
                        MoreInfoMessage = $"{RowCount} records inserted in {stopwatch.ElapsedMilliseconds / 1000} seconds.";
                    }
                    else
                    {
                        ErrorMessage = _MRIDB.LastActionMessage;
                        MoreInfoMessage = _MRIDB.MoreInfoMessage;
                        MoreInfoData = _MRIDB.MoreInfoData;
                        MoreInfoSource = _MRIDB.MoreInfoSource;
                        status = false;
                    }
                }
                else
                {
                    stopwatch.Stop();
                }
            }
        }

        private bool SaveFile()
        {
            bool status = true;
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);

            _logger.Information("Entering Save();");

            _ImportFileFullPath = Configuration.GetSection("ApplicationSettings").GetValue<string>("FileSavePath");
            if (_ImportFileFullPath.Right(1) != "\\")
                _ImportFileFullPath += '\\';
            _ImportFileFullPath += UploadedFile.FileName;



            if (_ImportFileFullPath != null)
            {
                System.IO.File.AppendAllText(@"log.txt", $"filename {_ImportFileFullPath}" + Environment.NewLine);
                try
                {
                    using (var stream = new FileStream(_ImportFileFullPath, FileMode.Create))
                    {
                        UploadedFile.CopyTo(stream);
                    }
                }
                catch (IOException ex)
                {
                    ErrorMessage = @$"Error uploading {UploadedFile.FileName}.  ";
                    MoreInfoSource = "Journal.cshtml.cs.SaveFile()";
                    MoreInfoMessage = ex.Message;
                    status = false;
                }
            }
            else
            {
                _logger.Information("filenme is null");
                ErrorMessage = "Can not read import file path";
                MoreInfoSource = "Journal.cshtml.cs.SaveFile()";
                MoreInfoMessage = "appsettings.json file is missing AppSettings\\FileSavePath key.";
                status = false;
            }
            return status;
        }
    }
}
