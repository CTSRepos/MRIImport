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
using Serilog.Core;
using Serilog.Context;
using DocumentFormat.OpenXml.Spreadsheet;

namespace MRIImport.Pages.Shared
{
    [Microsoft.AspNetCore.Mvc.IgnoreAntiforgeryToken(Order = 1001)]
    public class JournalModel : ViewModel
    {
        List<MRIEntity> _EntitiyList = new List<MRIEntity>();
        List<MRIJob> _JobList = new List<MRIJob>();
        List<MRIGLAccount> _AccountList = new List<MRIGLAccount>();
        List<MRIDepartment> _DepartmentList = new List<MRIDepartment>();
        List<MRIBasis> _BasisList = new List<MRIBasis>();
        List<MRIJournal> _JournalList = new List<MRIJournal>();
        MRIDB _MRIDB;
        XLSDB _XLSDB;
        XLSDBResult XLSDBData;

        private string ConnectionString { get; set; }
        private string _ImportFileFullPath { get; set; }
        private IConfiguration Configuration { get; set; }

        public JournalModel(IConfiguration config)
        {
            SessionID = Guid.NewGuid().ToString();

            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            LogContext.PushProperty("Session", this.SessionID);

            Serilog.Log.Information("Creating JournalModel");

            Configuration = config;

            ConnectionString = "";

            ServerInfo = $"{System.Net.Dns.GetHostName()}";

            AppVersion = "J-2023.03.27.01";

           
        }

        public void OnGet()
        {
            Db = Request.Query["db"].ToString();
            UserId = Request.Query["UserId"].ToString();
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            
        }

        public void OnPost()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("OnPost()");
            bool status = true;
            var stopwatch = new Stopwatch();
            int RowCount = 0;

            ErrorLog = new List<ErrorLog>();

            ServerInfo = $"{System.Net.Dns.GetHostName()}";

            stopwatch.Start();
            try
            {
                Db = Request.Query["db"].ToString();
                ConnectionString = Configuration.GetConnectionString(Db);
                if (ConnectionString == "" || ConnectionString == null)
                    ConnectionString = Configuration.GetConnectionString("DEFAULT");
                UserId = Request.Query["UserId"].ToString();


                Serilog.Log.Information("Connection String:" + ConnectionString.Left(50));


            }
            catch (Exception ex)
            {
                Serilog.Log.Error("Error getting connection info", ex.Message);
                ErrorMessage = "Error getting connection info";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }


            status = SaveFile();


            try
            {
                _MRIDB = new MRIDB(ConnectionString);
                Serilog.Log.Information("_MRIDB Created");
            }
            catch (Exception ex)
            {
                Serilog.Log.Error("Error creating MRIDB()", ex.Message);
                ErrorMessage = "Error creating MRIDB()";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);

            }

            try
            {
                _XLSDB = new XLSDB(this.SessionID);
                Serilog.Log.Information("_XLSDB Created");
            }
            catch (Exception ex)
            {
                Serilog.Log.Error("Error creating XLSDB()", ex.Message);
                ErrorMessage = "Error creating XLSDB()";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }

            if (status)
            {
                try
                {
                    XLSDBData = _XLSDB.ReadImportFile(_ImportFileFullPath, new MRIJournal());
                    if (!XLSDBData.LastActionSucessFul)
                    {
                        ErrorMessage = XLSDBData.LastActionMessage;
                        MoreInfoSource = XLSDBData.MoreInfoSource;
                        MoreInfoMessage = XLSDBData.MoreInfoMessage;
                        status = false;
                        Serilog.Log.Error("Error parsing file", XLSDBData.MoreInfoMessage);
                    }
                    else
                    {
                        Serilog.Log.Information($"file parsed");
                    }

                }
                catch (Exception ex)
                {
                    ErrorMessage = "Error parsing file";
                    MoreInfoMessage = ex.Message;
                    MoreInfoSource = "OnPost()";
                    status = false;
                    Serilog.Log.Error("Error saving file", ex.Message);
                }
            }

            try
            {
                if (status)
                {
                    _JournalList = new List<MRIJournal>();
                    foreach (var i in XLSDBData.XLSData)
                    {
                        RowCount++;
                        MRIJournal j = new MRIJournal();
                        j = (MRIJournal)i;
                        Serilog.Log.Information($"row:{RowCount} {j.PERIOD} {j.ENTITYID} {j.ACCTNUM}");
                        if (!j.PERIOD.IsNullOrEmpty() && !j.ENTITYID.IsNullOrEmpty() && !j.ACCTNUM.IsNullOrEmpty())
                        {
                            _JournalList.Add(j);
                        }
                    }

                    Serilog.Log.Information($"_JournalList populated with {_JournalList.Count()} records from {XLSDBData.XLSData.Count()}");
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error converting to MRIJournal().";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
                Serilog.Log.Error("Error populating _JournalList", ex.Message);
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
                Serilog.Log.Error(ex.Message);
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
                Serilog.Log.Error(ex.Message);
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
                Serilog.Log.Error(ex.Message);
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
                Serilog.Log.Error(ex.Message);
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
                Serilog.Log.Error(ex.Message);
            }

            //make sure the entityid are padded and upper case
            //make sure all elements of the record exist
            //round the amount.  If the amount is not numeric set to 
            try
            {
                if (status)
                {
                    for (int x = 0; x < _JournalList.Count; x++)
                    {
                        var a = _JournalList[x];
                        a.ENTITYID = a.ENTITYID.PadLeft(5, '0');
                        a.ACCTNUM = a.ACCTNUM.ToUpper();
                        a.ENTITYID = a.ENTITYID.ToUpper();
                        if (!a.JOBCODE.IsNullOrEmpty())
                            a.JOBCODE = a.JOBCODE.ToUpper();
                        a.BASIS = a.BASIS.ToUpper();
                        a.SOURCE = a.SOURCE.ToUpper();
                        a.REF = a.REF.ToUpper();
                        if(a.AMT.IsNumeric())
                        {
                            a.AMT = Math.Round(Convert.ToDouble(a.AMT), 2).ToString("###0.00");
                        }
                        _JournalList[x] = a;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error converting to upper case";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
                Serilog.Log.Error(ex.Message);
            }


            if (status)
            {
                //Validate fields
                foreach (var j in _JournalList)
                {
                    Serilog.Log.Information($"validating {UploadedFile.Name} row...{j.LineNumber}");
                    
                    //check for valid account number
                    if (_AccountList.Where(a => a.ACCTNUM == j.ACCTNUM).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Account Number {j.ACCTNUM} is invalid or not active." });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid Account");
                    }
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Account");
                    }

                    //check if account requires jobcode
                    if (_AccountList.Where(a => a.ACCTNUM == j.ACCTNUM && a.JCREQ == "Y").Count() > 0 && j.JOBCODE.IsNullOrEmpty())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Job Code required for Account Number {j.ACCTNUM}." });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} Job Code required for Account Number {j.ACCTNUM}.");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} Job Code required for Account Number {j.ACCTNUM}.");
                    }

                    //check for valid entity
                    if (_EntitiyList.Where(a => a.ENTITYID == j.ENTITYID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Entity {j.ENTITYID} is invalid or not active." });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid Entity");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Entity");
                    }

                    //check for valid jobcode
                    if (!j.JOBCODE.IsNullOrEmpty())
                    {
                        if (_JobList.Where(a => a.JOBCODE == j.JOBCODE).Count() == 0)
                        {
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"JobCode {j.JOBCODE} is invalid or not active." });
                            status = false;
                            Serilog.Log.Information($"row...{j.LineNumber} invalid jobcode");
                        }
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid jobcode");
                    }

                    //check for valid department
                    if (_DepartmentList.Where(a => a.DEPARTMENT == j.DEPARTMENT).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Department {j.DEPARTMENT} is invalid or not active." });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid Department");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Department");
                    }

                    //check for valid basis
                    if (_BasisList.Where(a => a.BASIS == j.BASIS).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Basis {j.BASIS} is invalid or not active." });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid Basis");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Basis");
                    }

                    //check for valid amount
                    if (j.AMT.IsNullOrEmpty() || !j.AMT.IsNumeric())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Amount" });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid amount");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid amount");
                    }

                    //check for valid period
                    var datetest = j.PERIOD.Right(2) + "/01/" + j.PERIOD.Left(4);
                    if (j.PERIOD.IsNullOrEmpty() || !datetest.IsDate())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Period" });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid Period");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Period");
                    }

                    //check for valid entry date
                    if (!j.ENTRDATE.IsDate())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Entry Date" });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid Entry Date");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Entry Date");
                    }

                    //check for valid status
                    if (j.STATUS != "P" && j.STATUS != "U")
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Status" });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid Status");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Status");
                    }

                    //check for valid ref
                    if (j.REF.IsNullOrEmpty())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Ref" });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid ref");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid ref");
                    }

                    //check for closed period
                    if (status)
                    {
                        if (_EntitiyList.Where(a => a.ENTITYID == j.ENTITYID && Convert.ToInt32(a.CURPED) > Convert.ToInt32(j.PERIOD)).Count() > 0)
                        {
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Period {j.PERIOD.Right(2) + "/" + j.PERIOD.Left(4)} is closed." });
                            status = false;
                            Serilog.Log.Information($"row...{j.LineNumber} Period Closed");
                        }
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} Open Period");
                    }

                    //check for period>maxperiod
                    if (status)
                    {
                        if (_EntitiyList.Where(a => a.ENTITYID == j.ENTITYID && Convert.ToInt32(a.MAXPD) < Convert.ToInt32(j.PERIOD)).Count() > 0)
                        {
                            string maxperiod = _EntitiyList.Where(a => a.ENTITYID == j.ENTITYID).Select(_ => _.MAXPD).FirstOrDefault();
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Period {j.PERIOD.Right(2) + "/" + j.PERIOD.Left(4)} is after maximum period {maxperiod.Right(2) + "/" + maxperiod.Left(4)}." });
                            status = false;
                            Serilog.Log.Information($"row...{j.LineNumber} Period Closed");
                        }
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} Period < Max Period");
                    }
                    //check for valid source
                    if (j.SOURCE=="AP" || j.SOURCE=="CM" || j.SOURCE=="RM" || j.SOURCE=="AR" || j.SOURCE=="JC")
                    {
                        ErrorMessage = "File not imported due to invalid souorce. Cannot use sources AP, CM, RM, AR, JC";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Invalid Source" });
                        status = false;
                        Serilog.Log.Information($"row...{j.LineNumber} invalid source");
                    }
                    else
                    {
                        Serilog.Log.Information($"row...{j.LineNumber} valid Source");
                    }

                    var sourceErros = from x in _JournalList
                                      where x.REF == j.REF
                                      where x.SOURCE != j.SOURCE
                                      select x;
                    if(sourceErros.Count() > 0)
                    {
                        ErrorMessage = "File not imported due to Invalid Source. All sources must be the same for the same reference number";
                        status = false;
                        Serilog.Log.Information($"Invalid Source"); 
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
                            Serilog.Log.Information($"Ref {jref} is out of balance by ${total.ToString("#,##0.00")}.");
                        }
                    }
                }

                //make sure the entries balance - ENTITYID
                if (status)
                {
                    var entities = _JournalList.Select(a => a.ENTITYID).Distinct();
                    foreach (var ent in entities)
                    {
                        double total = 0;
                        foreach (var a in _JournalList.Where(a => a.ENTITYID == ent).Select(x => x.AMT))
                        {
                            total += Math.Round(Convert.ToDouble(a), 2);
                        }
                        if (Math.Round(total, 2) != 0)
                        {
                            ErrorMessage = "File not imported due to validation errors.";
                            ErrorLog.Add(new ErrorLog { LineNumber = 0, Message = $"Entity {ent} is out of balance by ${total.ToString("#,##0.00")}." });
                            status = false;
                            Serilog.Log.Information($"Entity {ent} is out of balance by ${total.ToString("#,##0.00")}.");
                        }
                    }
                }


                if (status)
                {
                    var keepGLRefs = Configuration.GetSection("ApplicationSettings").GetValue<bool>("KeepGLRefs");
                    Serilog.Log.Information($"Uploading Journal Entries: KeepGLRefs{keepGLRefs}");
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
                        Serilog.Log.Information("File not imported");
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
            Serilog.Log.Information("Entering Save();");

            _ImportFileFullPath = Configuration.GetSection("ApplicationSettings").GetValue<string>("FileSavePath");
            if (_ImportFileFullPath.Right(1) != "\\")
                _ImportFileFullPath += '\\';
            _ImportFileFullPath += UploadedFile.FileName.ToLower().Replace(".xlsx",DateTime.Now.ToString("_MM_dd_yyyy_hh_mm_ss")+".xlsx");



            if (_ImportFileFullPath != null)
            {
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
                    Serilog.Log.Error($"Error saving {_ImportFileFullPath}", ex.Message);
                    status = false;
                    Serilog.Log.Error(ex.Message);
                }
            }
            else
            {
                Serilog.Log.Information("filenme is null");
                ErrorMessage = "Can not read import file path";
                MoreInfoSource = "Journal.cshtml.cs.SaveFile()";
                MoreInfoMessage = "appsettings.json file is missing AppSettings\\FileSavePath key.";
                status = false;
            }
            return status;
        }

    }
}
