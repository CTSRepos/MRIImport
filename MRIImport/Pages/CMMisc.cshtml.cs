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
    public class CMMiscModel : ViewModel
    {
        private IConfiguration Configuration { get; set; }
        List<MRIBuilding> _BuildingList = new List<MRIBuilding>();
        List<MRILease> _LeaseList = new List<MRILease>();
        List<MRICMMisc> _CMMiscList = new List<MRICMMisc>();
        List<MRIIncomeCategory> _IncomeCategoryList = new List<MRIIncomeCategory>();
        ILogger _logger;

        MRIDB _MRIDB;
        XLSDB _XLSDB;
        XLSDBResult XLSDBData;
        public CMMiscModel(IConfiguration config)
        {
            Configuration = config;
            ConnectionString = "";

            _logger = new LoggerConfiguration()
            .WriteTo.File("Logs/log.txt")
            .Enrich.FromLogContext()
            .CreateLogger();

            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            _logger.Information("Creating CMMiscModel");
        }

        private string ConnectionString { get; set; }

        private string _ImportFileFullPath { get; set; }

        public void OnGet()
        {
            Db = Request.Query["db"].ToString();
            UserId = Request.Query["UserId"].ToString();
        }

        public void OnPost()
        {
            bool status = true;
            var stopwatch = new Stopwatch();
            int RowCount = 0;
            ErrorLog = new List<ErrorLog>();

            stopwatch.Start();

            Db = Request.Query["db"].ToString();
            ConnectionString = Configuration.GetConnectionString(Db);
            if (ConnectionString == "")
                ConnectionString = Configuration.GetConnectionString("DEFAULT");
            UserId = Request.Query["UserId"].ToString();

            _MRIDB = new MRIDB(ConnectionString, _logger);
            _XLSDB = new XLSDB(_logger);

            status = SaveFile();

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

            if (status)
            {
                foreach (var i in XLSDBData.XLSData)
                {
                    RowCount++;
                    _CMMiscList.Add((MRICMMisc)i);
                }
            }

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

        }
        private bool SaveFile()
        {
            bool status = true;
            _ImportFileFullPath = Configuration.GetSection("ApplicationSettings").GetValue<string>("FileSavePath");
            if (_ImportFileFullPath.Right(1) != "\\")
                _ImportFileFullPath += '\\';
            _ImportFileFullPath += UploadedFile.FileName;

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
