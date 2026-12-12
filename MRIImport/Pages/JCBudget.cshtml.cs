using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CTSCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MRIImport.Models;
using MRILib;
using MRILib.Models;
using Serilog.Context;
using Serilog.Core;

namespace MRIImport.Pages
{

    [IgnoreAntiforgeryToken(Order = 1001)]
    public class JCBudgetModel : ViewModel
    {

        List<JCBudget> _JCBudgetsList = new List<JCBudget>();
        List<MRIBudgetType> _BudTypeList = new List<MRIBudgetType>();
        List<MRIEntity> _EntitiyList = new List<MRIEntity>();

        MRIDB _MRIDB;
        XLSDB _XLSDB;
        XLSDBResult XLSDBData;
        private string ConnectionString { get; set; }
        private string _ImportFileFullPath { get; set; }
        private IConfiguration Configuration { get; set; }

        public JCBudgetModel(IConfiguration config)
        {
            SessionID = Guid.NewGuid().ToString();
            ConnectionString = "";
            Configuration = config;
        }

        public void OnGet()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("OnGet()");
            Db = Request.Query["db"].ToString();
            UserId = Request.Query["UserId"].ToString();

            ServerInfo = $"{System.Net.Dns.GetHostName()}";
        }

        public void OnPost()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("OnPost()");
            bool status = true;
            bool updateBudget = Request.Form["updateBudget"] == "on" ? true : false;
            var stopwatch = new Stopwatch();
            int RowCount = 0;

            Db = Request.Query["db"].ToString();
            UserId = Request.Query["UserId"].ToString();
            
            ErrorLog = new List<ErrorLog>();
            
            ServerInfo = $"{System.Net.Dns.GetHostName()}";

            Serilog.Log.Information("Entering OnPost()");


            stopwatch.Start();
            try
            {
                Db = Request.Query["db"].ToString();
                ConnectionString = Configuration.GetConnectionString(Db);
                if (ConnectionString == "" || ConnectionString == null)
                    ConnectionString = Configuration.GetConnectionString("DEFAULT");
                UserId = Request.Query["UserId"].ToString();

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
                    _JCBudgetsList.Clear();
                    XLSDBData = _XLSDB.ReadImportFile(_ImportFileFullPath, new JCBudget());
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
                    Serilog.Log.Error(ex.Message);
                }
            }

            try
            {
                if (status)
                {
                    _JCBudgetsList = new List<JCBudget>();
                    foreach (var i in XLSDBData.XLSData)
                    {
                        JCBudget j = new JCBudget();
                        j = (JCBudget)i;
                       // if (!j.PERIOD.IsNullOrEmpty() && !j.ENTITYID.IsNullOrEmpty() && !j.ACCTNUM.IsNullOrEmpty())
                        //{
                            _JCBudgetsList.Add(j);
                       // }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error converting to MRIBudget().";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
                Serilog.Log.Error(ex.Message);
            }


            //make sure the entityid are padded and upper case
            if(status)
            {
                for (int x=0; x<_JCBudgetsList.Count; x++)
                {
                    var a = _JCBudgetsList[x];
                    a.ENTITYID = a.ENTITYID.PadLeft(5, '0');
                    //a.ACCTNUM = a.ACCTNUM.ToUpper();
                    _JCBudgetsList[x] = a;
                }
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
                Serilog.Log.Error(ex.Message);
            }

          

           


           

            if (status)
            {
                //Validate fields
                foreach (var j in _JCBudgetsList)
                {
                   

                    //check for valid entity
                    if (_EntitiyList.Where(a => a.ENTITYID == j.ENTITYID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Entity {j.ENTITYID} is invalid or not active." });
                        status = false;
                    }

                    //check for valid Budget Type
                    if (_BudTypeList.Where(a => a.BUDTYPE == j.BUDGETTYPE).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = j.LineNumber, Message = $"Budget Type {j.BUDGETTYPE} is invalid or not active." });
                        status = false;
                    }

                    

                    
                }

                if (status)
                {
                    status = _MRIDB.UploadJCBudget(_JCBudgetsList, UserId);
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
            
            _ImportFileFullPath = Configuration.GetSection("ApplicationSettings").GetValue<string>("FileSavePath");
            if (_ImportFileFullPath.Right(1) != "\\")
                _ImportFileFullPath += '\\';
            _ImportFileFullPath += UploadedFile.FileName;

            Serilog.Log.Information($"Saving {_ImportFileFullPath}");


            if (_ImportFileFullPath != null)
            {
                System.IO.File.AppendAllText(@"logs\\log.txt", $"filename {_ImportFileFullPath}" + Environment.NewLine);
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
