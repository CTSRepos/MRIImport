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
    public class EntityModel : ViewModel
    {

        MRIDB _MRIDB;
        XLSDB2 _XLSDB2;
        XLSDB2Result XLSDB2Data;
        XLSDB2Result XLSDB2Data2;
        private string ConnectionString { get; set; }
        private string _ImportFileFullPath { get; set; }
        private IConfiguration Configuration { get; set; }

        List<WIZEntity> _EntitiyList = new List<WIZEntity>();

        public EntityModel(IConfiguration config)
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
            var stopwatch = new Stopwatch();
            int RowCount = 0;
            int startRow = 0;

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
                _XLSDB2 = new XLSDB2(this.SessionID);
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
                    _EntitiyList.Clear();
                    XLSDB2Data = _XLSDB2.ReadImportFile(_ImportFileFullPath, new WIZEntity());
                    
                    if (!XLSDB2Data.LastActionSucessFul)
                    {
                        ErrorMessage = XLSDB2Data.LastActionMessage;
                        MoreInfoSource = XLSDB2Data.MoreInfoSource;
                        MoreInfoMessage = XLSDB2Data.MoreInfoMessage;
                        status = false;
                    }
                    startRow = XLSDB2Data.startRow;
                    XLSDB2Data2 = _XLSDB2.ReadImportFile2(_ImportFileFullPath, new WIZBank(),startRow);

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
                    _EntitiyList = new List<WIZEntity>();
                    foreach (var i in XLSDB2Data.XLSData)
                    {
                        WIZEntity j = new WIZEntity();
                        j = (WIZEntity)i;
                        _EntitiyList.Add(j);
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Error converting to WizEntity().";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "OnPost()";
                status = false;
                Serilog.Log.Error(ex.Message);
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
                    MoreInfoSource = "Entity.cshtml.cs.SaveFile()";
                    MoreInfoMessage = ex.Message;
                    status = false;
                    Serilog.Log.Error(ex.Message);
                }
            }
            else
            {
                Serilog.Log.Information("filenme is null");
                ErrorMessage = "Can not read import file path";
                MoreInfoSource = "Entity.cshtml.cs.SaveFile()";
                MoreInfoMessage = "appsettings.json file is missing AppSettings\\FileSavePath key.";
                status = false;
            }
            return status;
        }
    }
}
