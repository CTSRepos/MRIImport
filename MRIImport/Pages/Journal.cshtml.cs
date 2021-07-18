using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using MRILib;
using MRILib.Models;
using MRIImport.Models;
using CTSCore;
using Serilog;
using Serilog.Context;
using Microsoft.Extensions.Logging;

namespace MRIImport.Pages.Shared
{
    public class JournalModel : ViewModel
    {
        List<MRIEntity> _EntitiyList = new List<MRIEntity>();
        List<MRIJob> _JobList = new List<MRIJob>();
        List<MRIGLAccount> _AccountList = new List<MRIGLAccount>();
        List<MRIDepartment> _DepartmentList = new List<MRIDepartment>();
        List<MRIBasis> _BasisList = new List<MRIBasis>();
        List<MRIJournal> _JournalList = new List<MRIJournal>();
        Serilog.ILogger _logger;
        MRIDB _MRIDB;
        XLSDB _XLSDB;
        XLSDBResult XLSDBData;

        private string ConnectionString { get; set; }
        private string _ImportFileFullPath { get; set; }
        private IConfiguration Configuration { get; set; }
        public JournalModel(IConfiguration config)
        {
            Configuration = config;
            ConnectionString = "";

            _logger = new LoggerConfiguration()
            .WriteTo.File("Logs/log.txt")
            .Enrich.FromLogContext()
            .CreateLogger();

            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            _logger.Information("Creating JournalModel");

            ServerInfo = $"{System.Net.Dns.GetHostName()}";

        }



        public void OnGet()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Db = Request.Query["db"].ToString();
            UserId = Request.Query["UserId"].ToString();
            _logger.Information("Onget()   query={r}   DB={d}    UserId={u}", Request.QueryString, Db, UserId);
        }

        public void OnPost()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            _logger.Information("Entering OnPost()");
            System.IO.File.AppendAllText("log.txt", "Entering OnPost()" + Environment.NewLine);
            var logfile = @"Logs\logs.txt";

            bool status = true;
            var stopwatch = new Stopwatch();
            int RowCount = 0;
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
                System.IO.File.AppendAllText(logfile, "Getting variables" + Environment.NewLine);
            }
            catch (Exception ex)
            {
                _logger.Error("Error getting connection info {ex}", ex);
                ErrorMessage = "Error getting connection info";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
            }


            status = SaveFile();

            _logger.Information("Entering OnPost()");
            System.IO.File.AppendAllText(logfile, "File Saved" + Environment.NewLine);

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
            System.IO.File.AppendAllText(logfile, "Created MRIDB" + Environment.NewLine);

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
            System.IO.File.AppendAllText(logfile, "Created XLSDB" + Environment.NewLine);

            if (status)
            {
                try
                {
                    _JournalList.Clear();
                    XLSDBData = _XLSDB.ReadImportFile(_ImportFileFullPath, new MRIJournal());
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

            try
            {
                if (status)
                {
                    foreach (var i in XLSDBData.XLSData)
                    {
                        RowCount++;
                        _JournalList.Add((MRIJournal)i);
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error converting to MRIJourna().";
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
                    _JobList = _MRIDB.GetMRIJobLIst();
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
                foreach (var j in _JournalList)
                {
                    //check for valid account number
                    if (_AccountList.Where(a => a.ACCTNUM == j.ACCTNUM).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Account Number {j.ACCTNUM} is invalid or not active." });
                        status = false;
                    }

                    //check if account requires jobcode
                    if (_AccountList.Where(a => a.ACCTNUM == j.ACCTNUM && a.JCREQ == "Y").Count() > 0 && j.JOBCODE.IsNullOrEmpty())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Job Code required for Account Number {j.ACCTNUM}." });
                        status = false;
                    }

                    //check for valid entity
                    if (_EntitiyList.Where(a => a.ENTITYID == j.ENTITYID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Entity {j.ENTITYID} is invalid or not active." });
                        status = false;
                    }

                    //check for valid jobcode
                    if (!j.JOBCODE.IsNullOrEmpty())
                    {
                        if (_JobList.Where(a => a.JOBCODE == j.JOBCODE).Count() == 0)
                        {
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"JobCode {j.JOBCODE} is invalid or not active." });
                            status = false;
                        }
                    }

                    //check for valid department
                    if (_DepartmentList.Where(a => a.DEPARTMENT == j.DEPARTMENT).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Department {j.DEPARTMENT} is invalid or not active." });
                        status = false;
                    }

                    //check for valid basis
                    if (_BasisList.Where(a => a.BASIS == j.BASIS).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Basis {j.BASIS} is invalid or not active." });
                        status = false;
                    }

                    //check for valid amount
                    if (j.AMT.IsNullOrEmpty() || !j.AMT.IsNumeric())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Amount" });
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

                    //check for valid entry date
                    if (!j.ENTRDATE.IsDate())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Entry Date" });
                        status = false;
                    }

                    //check for valid status
                    if (j.STATUS != "P" && j.STATUS != "U")
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Status" });
                        status = false;
                    }

                    //check for valid ref
                    if (j.REF.IsNullOrEmpty())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Ref" });
                        status = false;
                    }

                    //check for closed period
                    if (status)
                    {
                        if (_EntitiyList.Where(a => a.ENTITYID == j.ENTITYID && Convert.ToInt32(a.CURPED) > Convert.ToInt32(j.PERIOD)).Count() > 0)
                        {
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Period {j.PERIOD.Right(2) + "/" + j.PERIOD.Left(4)} is closed." });
                            status = false;
                        }
                    }

                }

                //make sure the entries balance
                if (status)
                {
                    var references = _JournalList.Select(a => a.REF).Distinct();
                    foreach (var jref in references)
                    {
                        double total = 0;
                        foreach (var a in _JournalList.Where(a => a.REF == jref).Select(x => x.AMT))
                        {
                            total += Math.Round(Convert.ToDouble(a), 2);
                        }
                        if (Math.Round(total, 2) != 0)
                        {
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = 0, Message = $"Ref {jref} is out of balance by ${total.ToString("#,##0.00")}." });
                            status = false;
                        }
                    }
                }

                if (status)
                {
                    var keepGLRefs = Configuration.GetSection("ApplicationSettings").GetValue<bool>("KeepGLRefs");
                    status = _MRIDB.UploadJournal(_JournalList, UserId, keepGLRefs);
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
