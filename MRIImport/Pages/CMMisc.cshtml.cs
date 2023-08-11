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
    public class CMMiscModel : ViewModel
    {
        private IConfiguration Configuration { get; set; }
        List<MRIBuilding> _BuildingList = new List<MRIBuilding>();
        List<MRILease> _LeaseList = new List<MRILease>();
        List<MRICMMisc> _CMMiscList = new List<MRICMMisc>();
        List<MRIIncomeCategory> _IncomeCategoryList = new List<MRIIncomeCategory>();

        MRIDB _MRIDB;
        XLSDB _XLSDB;
        XLSDBResult XLSDBData;
        public CMMiscModel(IConfiguration config)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Creating CMMiscModel");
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
                    _CMMiscList.Clear();
                    XLSDBData = _XLSDB.ReadImportFile(_ImportFileFullPath, new MRICMMisc());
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
                _CMMiscList = new List<MRICMMisc>();
                foreach (var i in XLSDBData.XLSData)
                {
                    MRICMMisc j = new MRICMMisc();
                    j = (MRICMMisc)i;
                    if (!j.BLDGID.IsNullOrEmpty() && !j.LEASID.IsNullOrEmpty()  && !j.INCCAT.IsNullOrEmpty())
                    {
                        _CMMiscList.Add(j);
                    }
                }
            }

            try
            {
                if (status)
                {
                    _BuildingList = _MRIDB.GetMRIBuildingList();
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
                    _LeaseList = _MRIDB.GetMRILeaseList();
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
                Serilog.Log.Error("Error reading lease list", ex.Message);
                ErrorMessage = "error reading lease list";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }

            try
            {
                if (status)
                {
                    _IncomeCategoryList = _MRIDB.GetMRIIncomeCategoryList();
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
                Serilog.Log.Error("Error reading income category list", ex.Message);
                ErrorMessage = "error reading income category list";
                MoreInfoSource = "OnPost()";
                MoreInfoMessage = ex.ToString();
                status = false;
                Serilog.Log.Error(ex.Message);
            }

            if (status)
            {
                //validate the data 
                foreach ( var c in  _CMMiscList)
                {
                    //check for building
                    if (_BuildingList.Where(a => a.BLDGID == c.BLDGID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Building {c.BLDGID} is invalid or not active." });
                        status = false;
                    }

                    //check for valid lease
                    if (_LeaseList.Where(a => a.BLDGID == c.BLDGID && a.LEASID == c.LEASID).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Building/Lease {c.BLDGID}/{c.LEASID} is invalid or not active." });
                        status = false;
                    }

                    //check for Inome Category
                    if (_IncomeCategoryList.Where(a => a.INCCAT == c.INCCAT).Count() == 0)
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Income Category {c.INCCAT} is invalid or not active." });
                        status = false;
                    }

                    //Check the Souce code
                    if (c.SRCCODE != "CH" && c.SRCCODE!="NC")
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Source Code {c.SRCCODE} is invalid.  Must be CH/NC." });
                        status = false;
                    }

                    //check the amount
                    if (!c.TRANAMT.IsNumeric())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Invalid Amount" });
                        status = false;
                    }

                    //check the item
                    if (!c.ITEM.IsNumeric())
                    {
                        ErrorMessage = "File not imported due to validation errors.";
                        ErrorLog.Add(new ErrorLog { LineNumber = c.LineNumber, Message = $"Invalid Item Number" });
                        status = false;
                    }

                }
            }

            if(status)
            {
                status = _MRIDB.UploadCMBatch(_CMMiscList, UserId, batchdate, batchdescrptn);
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
                MoreInfoSource = "Journal.cshtml.cs.SaveFile()";
                MoreInfoMessage = "appsettings.json file is missing AppSettings\\FileSavePath key.";
                status = false;
            }
            return status;
        }
    }
}
