using CTSCore;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using MRIImport.Models;
using MRILib.Models;
using MRILib;
using Serilog.Context;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System;
using System.Linq;

namespace MRIImport.Pages
{
    [IgnoreAntiforgeryToken(Order = 1001)]
    public class ARMiscModel : ViewModel
    {
        private IConfiguration Configuration { get; set; }
        List<MRIEntity> _EntityList = new List<MRIEntity>();
        List<MRIARAccount> _AccountList = new List<MRIARAccount>();
        List<MRIARMisc> _ARMiscList = new List<MRIARMisc>();
        List<MRIIncomeCategory> _IncomeCategoryList = new List<MRIIncomeCategory>();

        MRIDB _MRIDB;
        XLSDB _XLSDB;
        XLSDBResult XLSDBData;
        public ARMiscModel(IConfiguration config)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Creating ARMiscModel");
            Configuration = config;
            ConnectionString = "";
        }

        private string ConnectionString { get; set; }

        private string _ImportFileFullPath { get; set; }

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
            var stopwatch = new Stopwatch();
            int RowCount = 0;
            string batchdate = "";
            string batchdescrptn = "";


            ErrorLog = new List<ErrorLog>();

            ServerInfo = $"{System.Net.Dns.GetHostName()}";

            stopwatch.Start();

            try
            {
                Db = Request.Query["db"].ToString();
                UserId = Request.Query["UserId"].ToString();

                batchdate = Request.Form["batch-date"];
                batchdescrptn = Request.Form["batch-desc"];

                ConnectionString = Configuration.GetConnectionString(Db);
                if (ConnectionString == "")
                    ConnectionString = Configuration.GetConnectionString("DEFAULT");


            }
            catch (Exception ex)
            {
                Serilog.Log.Error("Error getting form values {ex}", ex.Message);
                ErrorMessage = "Error getting form values";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }


            try
            {
                _MRIDB = new MRIDB(ConnectionString);
            }
            catch (Exception ex)
            {
                Serilog.Log.Error("error creating MRIDB", ex.Message);
                ErrorMessage = "Error creating MRIDB;";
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
                Serilog.Log.Error("Error creating XLSDB", ex.Message);
                ErrorMessage = "Error creating XLSDB";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }

            try
            {
                status = SaveFile();
            }
            catch (Exception ex)
            {
                Serilog.Log.Error("Error saving files", ex.Message);
                ErrorMessage = "Error saving file";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }


            try
            {
                if (status)
                {
                    _ARMiscList.Clear();
                    XLSDBData = _XLSDB.ReadImportFile(_ImportFileFullPath, new MRIARMisc());
                    if (!XLSDBData.LastActionSucessFul)
                    {
                        ErrorMessage = XLSDBData.LastActionMessage;
                        MoreInfoSource = XLSDBData.MoreInfoSource;
                        MoreInfoMessage = XLSDBData.MoreInfoMessage;
                        status = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Error("Error saving files", ex.Message);
                ErrorMessage = "Error saving file";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }

            if (status)
            {
                _ARMiscList = new List<MRIARMisc>();
                foreach (var i in XLSDBData.XLSData)
                {
                    MRIARMisc j = new MRIARMisc();
                    j = (MRIARMisc)i;
                    _ARMiscList.Add(j);
                    
                }
            }


            try
            {
                if (status)
                {
                    _EntityList = _MRIDB.GetMRIEntityList();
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
                Serilog.Log.Error("Error reading building list", ex.Message);
                ErrorMessage = "error reading building list";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }

            try
            {
                if (status)
                {
                    _AccountList = _MRIDB.GetMRIARAccountList();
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
                Serilog.Log.Error("Error reading AR Account list", ex.Message);
                ErrorMessage = "error reading AR Account list";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }



            if (status)
            {
                //validate the data 
                foreach (var c in _ARMiscList)
                {
                    //check for entity
                    if (_EntityList.Where(a => a.ENTITYID == c.ENTITYID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Entity {c.ENTITYID} is invalid or not active." });
                        status = false;
                    }

                    //check for account
                    if (_AccountList.Where(a => a.ACCOUNTID == c.ACCOUNTID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Account {c.ACCOUNTID} is invalid or not active." });
                        status = false;
                    }

                    //check the amount
                    if (!c.TRANAMT.IsNumeric())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Invalid Amount" });
                        status = false;
                    }
                }
            }

            if (status)
            {
                status = _MRIDB.UploadARBatch(_ARMiscList, UserId, batchdate, batchdescrptn);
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

        private bool SaveFile()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            bool status = true;
            _ImportFileFullPath = Configuration.GetSection("ApplicationSettings").GetValue<string>("FileSavePath");
            if (_ImportFileFullPath.Right(1) != "\\")
                _ImportFileFullPath += '\\';
            _ImportFileFullPath += UploadedFile.FileName;

            Serilog.Log.Information($"Saving: {_ImportFileFullPath}");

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
                    status = false;
                    Serilog.Log.Error(ex.Message);
                }
            }
            else
            {
                ErrorMessage = "Can not read import file path";
                MoreInfoSource = "ARMisc.cshtml.cs.SaveFile()";
                MoreInfoMessage = "appsettings.json file is missing AppSettings\\FileSavePath key.";
                status = false;
            }
            return status;
        }
    }
}
