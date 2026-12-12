using System;
using System.Collections.Generic;
using MRILib.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;
using Serilog;
using Serilog.Core;
using Serilog.Context;

namespace MRILib
{
    public class MRIDB
    {
        string _ConnectionString;
        SqlConnection _cn;
        public bool LastActionSucessFul { get; set; }
        public string LastActionMessage { get; set; }
        public string MoreInfoMessage { get; set; }
        public string MoreInfoSource { get; set; }
        public string MoreInfoData { get; set; }
        public MRIDB(string ConnectionString)
        {

            _ConnectionString = ConnectionString;
            _cn = new SqlConnection(_ConnectionString);
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Creating MRIDB");
        }

        public List<MRIEntity> GetMRIEntityList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Entity List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIEntity> list = new List<MRIEntity>();
            string sql = @"SELECT 
                                    RTRIM(ENTITYID) ENTITYID
                                    ,RTRIM(NAME) NAME
                                    ,CURPED
                                    ,dbo.udf_NewPeriod(curped,isnull(maxopen,4)) MAXPD
                                    FROM ENTITY (NOLOCK) 
                                    ORDER BY ENTITYID";

            try
            {

                list = _cn.Query<MRIEntity>(sql).ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load entity list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIEntityList()";
                LastActionSucessFul = false;
                Serilog.Log.Error(ex.Message, sql);
            }
            Serilog.Log.Information("Leaving GetMRIEntityList()");
            return list;
        }

        public List<MRIARAccount> GetMRIARAccountList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting AR Account List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIARAccount> list = new List<MRIARAccount>();
            string sql = @"SELECT 
                                    RTRIM(ACCOUNTID) ACCOUNTID
                                    FROM ACCOUNT (NOLOCK) 
                                    ";

            try
            {

                list = _cn.Query<MRIARAccount>(sql).ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load AR account list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIARAccountList()";
                LastActionSucessFul = false;
                Serilog.Log.Error(ex.Message, sql);
            }
            Serilog.Log.Information("Leaving GetMRIARAccountList()");
            return list;
        }

        public List<MRIGLAccount> GetMRIAccountList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting GL Account List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            var sql = @"SELECT 
                                    UPPER(RTRIM(ACCTNUM)) ACCTNUM
                                    ,RTRIM(ACCTNAME) ACCTNAME
                                    ,ISNULL(ACTIVE,'Y') ACTIVE
                                    ,ISNULL(JCREQ,'N') JCREQ
                                    FROM GACC (NOLOCK) 
                                    WHERE 1=1
                                    AND TYPE IN ('B','C','I')
                                    AND ACTIVE='Y' 
                                    ORDER BY ACCTNUM";
            List<MRIGLAccount> list = new List<MRIGLAccount>();
            try
            {
                list = _cn.Query<MRIGLAccount>(sql).ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load GL account list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIAccountList()";
                LastActionSucessFul = false;
                Serilog.Log.Error(ex.Message, sql);
            }

            Serilog.Log.Information("Leaving GetMRIAccountList()");

            return list;
        }

        public List<MRIDepartment> GetMRIDepartmentList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Department List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIDepartment> list = new List<MRIDepartment>();
            var sql = @"SELECT 
                        RTRIM(DEPARTMENT) DEPARTMENT
                        ,RTRIM(DESCRPN) DESCRPN
                        FROM GDEP 
                        ORDER BY DEPARTMENT";
            try
            {
                list = _cn.Query<MRIDepartment>(sql).ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load Department list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIDepartmentList()";
                LastActionSucessFul = false;
                Serilog.Log.Error(ex.Message, sql);
            }
            Serilog.Log.Information("Leaving GetMRIDepartmentList()");
            return list;
        }

        public List<MRIBudget> GetMRILockedBudgetsList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Locked Budget List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIBudget> list = new List<MRIBudget>();
            var sql = @"
                    SELECT DISTINCT RTRIM(ENTITYID) ENTITYID
                                    ,RTRIM(BUDTYPE) BUDTYPE 
                                    ,RTRIM(DEPARTMENT) DEPARTMENT
                                    ,RTRIM(PERIOD) PERIOD
                                    ,RTRIM(BASIS) BASIS FROM BUDGETS (NOLOCK) 
                    WHERE 1=1 and LOCKED='Y'";
            try
            {
                list = _cn.Query<MRIBudget>(sql).ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load Locked Budget list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRILockedBudgetsList()";
                LastActionSucessFul = false;
                Serilog.Log.Error(ex.Message, sql);
            }
            Serilog.Log.Information("Leaving GetMRILockedBudgetsList()");
            return list;
        }

        public List<MRIBudgetType> GetMRIBudgetTypeList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Budget Type");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIBudgetType> list = new List<MRIBudgetType>();
            try
            {
                list = _cn.Query<MRIBudgetType>(@"SELECT 
                                    RTRIM(BUDTYPE) BUDTYPE
                                    ,rtrim(DESCRPTN) DESCRPTN
                                    FROM GBTY (NOLOCK) 
                                    WHERE 1=1
                                    ORDER BY BUDTYPE").ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load Budget Type list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIBudgetTypeList()";
                LastActionSucessFul = false;
            }
            Serilog.Log.Information("Leaving GetMRIBudgetTypeList()");
            return list;
        }

        public List<MRIBasis> GetMRIBasisList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Basis List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIBasis> list = new List<MRIBasis>();
            try
            {
                list = _cn.Query<MRIBasis>(@"SELECT 
                                    RTRIM(BASIS) BASIS
                                    ,rtrim(DESCRPTN) DESCRPTN
                                    FROM BTYP (NOLOCK) 
                                    WHERE 1=1
                                    ORDER BY BASIS").ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load Basis list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIBasisList()";
                LastActionSucessFul = false;
            }
            Serilog.Log.Information("Leaving GetMRBasisList()");
            return list;
        }

        public List<MRIJob> GetMRIJobLIst()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Job List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIJob> list = new List<MRIJob>();
            try
            {
                list = _cn.Query<MRIJob>(@"SELECT 
                                    RTRIM(JOBCODE) JOBCODE
                                    ,rtrim(DESCRPTN) DESCRPTN
                                    ,ISNULL(JACTIVE,'N') JACTIVE
                                    FROM GJOB (NOLOCK) 
                                    WHERE 1=1
                                    AND JACTIVE='Y' 
                                    ORDER BY JOBCODE").ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load Job Code list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIJobList()";
                LastActionSucessFul = false;
            }
            Serilog.Log.Information("Leaving GetMRIJobList()");
            return list;
        }

        public List<MRIBuilding> GetMRIBuildingList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Building List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIBuilding> list = new List<MRIBuilding>();
            try
            {
                list = _cn.Query<MRIBuilding>(@"SELECT 
                                    RTRIM(BLDGID) BLDGID
                                    ,RTRIM(BLDGNAME) BLDGNAME
                                    FROM BLDG (NOLOCK) 
                                    ORDER BY BLDGID").ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load building list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIBuildingList()";
                LastActionSucessFul = false;
            }
            Serilog.Log.Information("Leaving GetMRIBuildingList()");
            return list;
        }

        public List<MRIIncomeCategory> GetMRIIncomeCategoryList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Getting Income Category");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRIIncomeCategory> list = new List<MRIIncomeCategory>();
            try
            {
                list = _cn.Query<MRIIncomeCategory>(@"SELECT 
                                    RTRIM(INCCAT) INCCAT
                                    ,RTRIM(DESCRPTN) DESCRPTN
                                    FROM INCH (NOLOCK) 
                                    ORDER BY INCCAT").ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load income category list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRIIncomeCategoryList()";
                LastActionSucessFul = false;
            }
            Serilog.Log.Information("Leaving GetMRIIncomeCategoryList()");
            return list;
        }


        public List<MRILease> GetMRILeaseList()
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Geting Lease List");
            LastActionSucessFul = true;
            LastActionMessage = null;
            List<MRILease> list = new List<MRILease>();
            try
            {
                list = _cn.Query<MRILease>(@"SELECT 
                                    RTRIM(BLDGID) BLDGID
                                    ,RTRIM(LEASID) LEASID
                                    ,RTRIM(OCCPNAME) OCCPNAME
                                    ,RTRIM(MOCCPID) MOCCPID
                                    ,RTRIM(OCCPSTAT) OCCPSTAT
                                    FROM LEAS (NOLOCK) 
                                    ORDER BY BLDGID,LEASID").ToList();
            }
            catch (SqlException ex)
            {
                LastActionMessage = "Could not load lease list.";
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.GetMRILeaseList()";
                LastActionSucessFul = false;
            }
            Serilog.Log.Information("Leaving GetMRILeaseList()");
            return list;
        }


        public bool UploadCMBatch(List<MRICMMisc> data, string userId, string batchdate, string descrptn)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Uploading CM Batch");
            bool status = true;
            string sql = "";
            int rowno = 1;
            int mriseq = 0;
            int reflen = 0;
            string cmbatchid = "";
            //Get LastUsed from MRISEQ
            try
            {
                mriseq = _cn.Query<int>("select lastused from mriseq where seqid='CMBATCH'").FirstOrDefault();
            }
            catch (SqlException ex)
            {
                status = false;
                LastActionMessage = $"Can not get CMBATCH sequence number from MRISEQ";
                LastActionSucessFul = false;
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.UploadJOurnal()";
            }

            //Get the Len of CMBTCH.CMBATCHID
            if (status)
            {
                try
                {
                    reflen = _cn.Query<int>("select FLDLENGTH from MRIField where tablename='CMBTCH' and FIELDNAME = 'CMBATCHID'").FirstOrDefault();
                }
                catch (SqlException ex)
                {
                    status = false;
                    LastActionMessage = $"Can not get CMBATCHID sequence number from MRISEQ";
                    LastActionSucessFul = false;
                    MoreInfoMessage = ex.Message;
                    MoreInfoSource = "MRIDB.UploadJOurnal()";
                }
            }

            //insert the records
            if (status)
            {
                using (_cn)
                {

                    //Open the database
                    try
                    {
                        _cn.Open();
                    }
                    catch (SqlException ex)
                    {
                        status = false;
                        LastActionMessage = $"Error connecting to the database.";
                        LastActionSucessFul = false;
                        MoreInfoMessage = ex.Message;
                        MoreInfoSource = "MRIDB.UploadJOurnal()";
                    }


                    using (var transaction = _cn.BeginTransaction())
                    {
                        try
                        {


                            //create the batch header record
                            cmbatchid = (mriseq + 1).ToString().PadRight(reflen, '0');
                            sql = @"INSERT INTO CMBTCH 
                                    (CMBATCHID,TYPE,STATUS,BATCHDATE,DESCRPTN,CONTENT,INPROGRESS,JOBCOST)
                                    VALUES (@P1,@P2,@P3,@P4,@P5,@P6,@P7,@P8)";

                            _cn.Execute(sql, new
                            {
                                P1 = cmbatchid
                                ,
                                P2 = "N"
                                ,
                                P3 = "O"
                                ,
                                P4 = batchdate
                                ,
                                P5 = descrptn
                                ,
                                P6 = "N"
                                ,
                                P7 = "N"
                                ,
                                P8 = "N"
                            }
                                , transaction);

                            _cn.Execute($"UPDATE MRISEQ SET LASTUSED = @P1 WHERE SEQID='CMBATCH'", new { P1 = Convert.ToInt32(cmbatchid) }, transaction);

                            foreach (var q in data)
                            {
                                rowno++;

                                sql = @"INSERT INTO CMMISC (CMBATCHID,ITEM,BLDGID,LEASID,TRANDATE,INCCAT,SRCCODE,DESCRPTN,TRANAMT,DEPARTMENT,POSTORDER)
                                       VALUES (@P01,@P02,@P03,@P04,@P05,@P06,@P07,@P08,@P09,@P10,@P11)";


                                _cn.Execute(sql, new
                                {
                                    P01 = cmbatchid
                                                        ,
                                    P02 = q.ITEM
                                                        ,
                                    P03 = q.BLDGID
                                                        ,
                                    P04 = q.LEASID
                                                        ,
                                    P05 = q.TRANDATE
                                                        ,
                                    P06 = q.INCCAT
                                                        ,
                                    P07 = q.SRCCODE
                                                        ,
                                    p08 = q.DESCRPTN
                                                        ,
                                    p09 = q.TRANAMT
                                                        ,
                                    p10 = "@"
                                                        ,
                                    p11 = q.ITEM
                                }, transaction);
                            }

                            transaction.Commit();
                            LastActionSucessFul = true;
                            LastActionMessage = $"{data.Count} rows imported into unposted batch {cmbatchid}";
                        }
                        catch (SqlException ex)
                        {
                            transaction.Rollback();
                            status = false;
                            if (ex.Message.IndexOf("Violation of PRIMARY KEY constraint") >= 0)
                                LastActionMessage = $"File not Imported: Row {rowno} could not be saved beacuse it already exists";
                            else
                                LastActionMessage = $"File not Imported: Error saving row {rowno}";
                            LastActionSucessFul = false;
                            MoreInfoMessage = ex.Message;
                            MoreInfoSource = "MRIDB.UploadJOurnal()";
                            MoreInfoData = sql;
                            Serilog.Log.Error(ex.Message+"\n"+sql);
                        }


                    }

                }
            }

            return status;
        }

        public bool UploadARBatch(List<MRIARMisc> data, string userId, string batchdate, string descrptn)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Uploading AR Batch");
            bool status = true;
            string sql = "";
            int rowno = 1;
            int mriseq = 0;
            int reflen = 0;
            string arbatchid = "";
            //Get LastUsed from MRISEQ
            try
            {
                mriseq = _cn.Query<int>("select lastused from mriseq where seqid='ARBATCH'").FirstOrDefault();
            }
            catch (SqlException ex)
            {
                status = false;
                LastActionMessage = $"Can not get ARBATCH sequence number from MRISEQ";
                LastActionSucessFul = false;
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.UploadARBatch()";
            }

            //Get the Len of ARBTCH.ARBATCHID
            if (status)
            {
                try
                {
                    reflen = _cn.Query<int>("select FLDLENGTH from MRIField where tablename='ARBTCH' and FIELDNAME = 'ARBATCHID'").FirstOrDefault();
                }
                catch (SqlException ex)
                {
                    status = false;
                    LastActionMessage = $"Can not get ARBATCHID sequence number from MRISEQ";
                    LastActionSucessFul = false;
                    MoreInfoMessage = ex.Message;
                    MoreInfoSource = "MRIDB.UploadARBatch()";
                }
            }

            //insert the records
            if (status)
            {
                using (_cn)
                {

                    //Open the database
                    try
                    {
                        _cn.Open();
                    }
                    catch (SqlException ex)
                    {
                        status = false;
                        LastActionMessage = $"Error connecting to the database.";
                        LastActionSucessFul = false;
                        MoreInfoMessage = ex.Message;
                        MoreInfoSource = "MRIDB.UploadARBatch()";
                    }


                    using (var transaction = _cn.BeginTransaction())
                    {
                        try
                        {


                            //create the batch header record
                            arbatchid = (mriseq + 1).ToString().PadLeft(reflen, '0');
                            sql = @"insert into ARBTCH(ARBATCHID,STATUS,BATCHDATE,DESCRPTN,ARSYSCODE) 
                                    VALUES (@P1,'O',@P2,@P3,2)";

                            _cn.Execute(sql, new
                            {
                                P1 = arbatchid
                                ,
                                P2 = batchdate
                                ,
                                P3 = descrptn
                                
                            }
                                , transaction);

                            _cn.Execute($"UPDATE MRISEQ SET LASTUSED = @P1 WHERE SEQID='ARBATCH'", new { P1 = Convert.ToInt32(arbatchid) }, transaction);

                            foreach (var q in data)
                            {
                                rowno++;

                                sql = @"INSERT INTO ARMISC(ARBTCHID,ARITEM,ARSYSCODE,ACCOUNTID,ENTITYID,TRANDATE,ARINCCAT,SRCCODE,DESCRPTN,TRANAMT)
                                       VALUES (@P01,@P02,2,@P03,@P04,@P05,@P06,'CH',@P07,@P08)";


                                _cn.Execute(sql, new
                                {
                                    P01 = arbatchid
                                                        ,
                                    P02 = q.ARITEM
                                                        ,
                                    P03 = q.ACCOUNTID
                                                        ,
                                    P04 = q.ENTITYID
                                                        ,
                                    P05 = q.TRANDATE
                                                        ,
                                    P06 = q.ARINCCAT
                                                        ,
                                    p07 = q.DESCRPTN
                                                        ,
                                    p08 = q.TRANAMT
                                                        
                                }, transaction);
                            }

                            transaction.Commit();
                            LastActionSucessFul = true;
                            LastActionMessage = $"{data.Count} rows imported into unposted batch {arbatchid}";
                        }
                        catch (SqlException ex)
                        {
                            transaction.Rollback();
                            status = false;
                            if (ex.Message.IndexOf("Violation of PRIMARY KEY constraint") >= 0)
                                LastActionMessage = $"File not Imported: Row {rowno} could not be saved beacuse it already exists";
                            else
                                LastActionMessage = $"File not Imported: Error saving row {rowno}";
                            LastActionSucessFul = false;
                            MoreInfoMessage = ex.Message;
                            MoreInfoSource = "MRIDB.UploadARBatch()";
                            MoreInfoData = sql;
                            Serilog.Log.Error(ex.Message + "\n" + sql);
                        }


                    }

                }
            }

            return status;
        }

        public bool UploadBudget(List<MRIBudget> data, string UserId, bool updateBudget)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Uploading Budget");
            bool status = true;
            string sql = "";
            int rowno = 1;

            for (int i = 0; i < data.Count(); i++)
            {
                data[i].USERID = UserId;
                data[i].LASTDATE = DateTime.Now.ToString();
            }


            //Create the queries
            if (status)
            {
                for (int i = 0; i < data.Count; i++)
                {
                    StringBuilder query = new StringBuilder();

                    if (updateBudget)
                    {
                        query.Append($@"DELETE BUDGETS 
                                        WHERE 1=1 
                                        AND PERIOD=@PERIOD 
                                        AND ENTITYID=@ENTITYID 
                                        AND DEPARTMENT=@DEPARTMENT
                                        AND ACCTNUM=@ACCTNUM
                                        AND BASIS=@BASIS
                                        AND BUDTYPE=@BUDTYPE;");

                    }
                    int x = 0;
                    query.Append($"INSERT INTO {data[0].TableName} (");
                    foreach (var a in data[i].GetType().GetProperties())
                    {
                        if (a.Name != "SetProperty" && a.Name != "GetProperty" && a.Name != "TableName" && a.Name != "UpdateQuery" && a.Name != "LineNumber")
                        {
                            x++;
                            if (x > 1)
                                query.Append(",");
                            query.Append(a.Name);
                        }
                    }
                    query.Append(") VALUES (");


                    //add the parameters
                    x = 0;
                    foreach (var a in data[0].GetType().GetProperties())
                    {
                        if (a.Name != "SetProperty" && a.Name != "GetProperty" && a.Name != "TableName" && a.Name != "UpdateQuery" && a.Name != "LineNumber")
                        {
                            x++;
                            if (x > 1)
                                query.Append(",");
                            query.Append("@" + a.Name);
                        }
                    }
                    query.Append(")");
                    data[i].UpdateQuery = query.ToString();
                }
            }

            //insert the records
            if (status)
            {
                using (_cn)
                {
                    //Open the database
                    try
                    {
                        _cn.Open();
                    }
                    catch (SqlException ex)
                    {
                        status = false;
                        LastActionMessage = $"Error connecting to the database.";
                        LastActionSucessFul = false;
                        MoreInfoMessage = ex.Message;
                        MoreInfoSource = "MRIDB.UploadBudget()";
                        Serilog.Log.Error(ex.Message);
                    }

                    using (var transaction = _cn.BeginTransaction())
                    {
                        try
                        {
                            foreach (var q in data)
                            {
                                rowno++;
                                sql = q.UpdateQuery;
                                _cn.Execute(sql, q, transaction);
                            }


                            transaction.Commit();
                            LastActionSucessFul = true;
                            LastActionMessage = $"{data.Count} rows imported. ";
                            return status;
                        }
                        catch (SqlException ex)
                        {
                            sql += Environment.NewLine;
                            transaction.Rollback();
                            status = false;
                            if (ex.Message.IndexOf("Violation of PRIMARY KEY constraint") >= 0)
                                LastActionMessage = $"File not Imported: Row {rowno} could not be saved beacuse it already exists";
                            else
                                LastActionMessage = $"File not Imported: Error saving row {rowno}";
                            LastActionSucessFul = false;
                            MoreInfoMessage = ex.Message;
                            MoreInfoSource = "MRIDB.UploadJOurnal()";
                            MoreInfoData = sql;
                            Serilog.Log.Error(ex.Message + "\n" + sql);
                        }
                    }
                }
            }
            return status;

        }

        public bool UploadJCBudget(List<JCBudget> data, string UserId)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Uploading Job Cost Budget");
            bool status = true;
            string sql = "";
            string runsql = "";
            int rowno = 1;

            for (int i = 0; i < data.Count(); i++)
            {
                data[i].USERID = UserId;
                data[i].LASTDATE = DateTime.Now.ToString();
            }


            //Create the queries
            if (status)
            {
                string period = "";
                bool iszero = false;
                for (int i = 0; i < data.Count; i++)
                {
                    StringBuilder query = new StringBuilder();


                    if (data[i].TYPE=="ORG")
                    {
                        for (int j = 0; j < 12; j++)
                        {

                            iszero = false;
                            sql = $@"INSERT INTO JC_BUDGDETL(JOBCODE,JC_BUDGTYPE,ENTITYID,JC_PHASECODE,JC_COSTLIST,JC_COSTCODE,PERIOD,JC_BUDGITEM,ORIGAMT,DOCREFNO) 
                              VALUES('@JOBCODE','@BUDGETTYPE','@ENTITYID','@PHASECODE','@COSTLIST','@COSTCODE','@PERIOD',1,@ORIGAMT,0);";
                            sql = sql.Replace("@JOBCODE", data[i].JOBCODE);
                            sql = sql.Replace("@BUDGETTYPE", data[i].BUDGETTYPE);
                            sql = sql.Replace("@ENTITYID", data[i].ENTITYID);
                            sql = sql.Replace("@PHASECODE", data[i].PHASECODE);
                            sql = sql.Replace("@COSTLIST", data[i].COSTLIST);
                            sql = sql.Replace("@COSTCODE", data[i].COSTCODE);

                            switch (j)
                            {
                                case 0:
                                    if (data[i].JANAMT  == null || data[i].JANAMT == "0" || data[i].JANAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "01";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].JANAMT);
                                    break;
                                case 1:
                                    if (data[i].FEBAMT == null || data[i].FEBAMT == "0" || data[i].FEBAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "02";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].FEBAMT);
                                    break;
                                case 2:
                                    if (data[i].MARAMT == null || data[i].MARAMT == "0" || data[i].MARAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "03";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].MARAMT);
                                    break;
                                case 3:
                                    if (data[i].APRAMT == null || data[i].APRAMT == "0" || data[i].APRAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "04";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].APRAMT);
                                    break;
                                case 4:
                                    if (data[i].MAYAMT == null || data[i].MAYAMT == "0" || data[i].MAYAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "05";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].MAYAMT);
                                    break;
                                case 5:
                                    if (data[i].JUNAMT == null || data[i].JUNAMT == "0" || data[i].JUNAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "06";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].JUNAMT);
                                    break;
                                case 6:
                                    if (data[i].JULAMT == null || data[i].JULAMT == "0" || data[i].JULAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "07";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].JULAMT);
                                    break;
                                case 7:
                                    if (data[i].AUGAMT == null || data[i].AUGAMT == "0" || data[i].AUGAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "08";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].AUGAMT);
                                    break;
                                case 8:
                                    if (data[i].SEPAMT == null || data[i].SEPAMT == "0" || data[i].SEPAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "09";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].SEPAMT);
                                    break;
                                case 9:
                                    if (data[i].OCTAMT == null || data[i].OCTAMT == "0" || data[i].OCTAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "10";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].OCTAMT);
                                    break;
                                case 10:
                                    if (data[i].NOVAMT == null || data[i].NOVAMT == "0" || data[i].NOVAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "11";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].NOVAMT);
                                    break;
                                case 11:
                                    if (data[i].DECAMT == null || data[i].DECAMT == "0" || data[i].DECAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "12";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@ORIGAMT", data[i].DECAMT);
                                    break;

                            }


                            if(iszero == false) { query.Append(sql); }
                            


                        }
                    }

                    if (data[i].TYPE == "REV")
                    {
                        for (int j = 0; j < 12; j++)
                        {
                            iszero = false;

                            sql = $@"INSERT INTO JC_BUDGHIST(JOBCODE,JC_BUDGTYPE,ENTITYID,JC_PHASECODE,JC_COSTLIST,JC_COSTCODE,PERIOD,JC_BUDGITEM,DOCREFNO,UPDATEDT,UPDATENOTE,UPDATEAMT,UPDATETYPE,LASTDATE,USERID) 
                              VALUES('@JOBCODE','@BUDGETTYPE','@ENTITYID','@PHASECODE','@COSTLIST','@COSTCODE','@PERIOD',1,0,getdate(),'Revision',@AMOUNT,'REV',getdate(),'@USERID');";
                            sql = sql.Replace("@JOBCODE", data[i].JOBCODE);
                            sql = sql.Replace("@BUDGETTYPE", data[i].BUDGETTYPE);
                            sql = sql.Replace("@ENTITYID", data[i].ENTITYID);
                            sql = sql.Replace("@PHASECODE", data[i].PHASECODE);
                            sql = sql.Replace("@COSTLIST", data[i].COSTLIST);
                            sql = sql.Replace("@COSTCODE", data[i].COSTCODE);
                            sql = sql.Replace("@USERID", data[i].USERID);

                            switch (j)
                            {
                                case 0:
                                    if (data[i].JANAMT == null || data[i].JANAMT == "0" || data[i].JANAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "01";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].JANAMT);
                                    break;
                                case 1:
                                    if (data[i].FEBAMT == null || data[i].FEBAMT == "0" || data[i].FEBAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "02";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].FEBAMT);
                                    break;
                                case 2:
                                    if (data[i].MARAMT == null || data[i].MARAMT == "0" || data[i].MARAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "03";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].MARAMT);
                                    break;
                                case 3:
                                    if (data[i].APRAMT == null || data[i].APRAMT == "0" || data[i].APRAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "04";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].APRAMT);
                                    break;
                                case 4:
                                    if (data[i].MAYAMT == null || data[i].MAYAMT == "0" || data[i].MAYAMT == "") { iszero = true; }
                                    period = data[i].YEAR + "05";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].MAYAMT);
                                    break;
                                case 5:
                                    if (data[i].JUNAMT == null || data[i].JUNAMT == "0" || data[i].JUNAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "06";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].JUNAMT);
                                    break;
                                case 6:
                                    if (data[i].JULAMT == null || data[i].JULAMT == "0" || data[i].JULAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "07";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].JULAMT);
                                    break;
                                case 7:
                                    if (data[i].AUGAMT == null || data[i].AUGAMT == "0" || data[i].AUGAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "08";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].AUGAMT);
                                    break;
                                case 8:
                                    if (data[i].SEPAMT == null || data[i].SEPAMT == "0" || data[i].SEPAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "09";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].SEPAMT);
                                    break;
                                case 9:
                                    if (data[i].OCTAMT == null || data[i].OCTAMT == "0" || data[i].OCTAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "10";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].OCTAMT);
                                    break;
                                case 10:
                                    if (data[i].NOVAMT == null || data[i].NOVAMT == "0" || data[i].NOVAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "11";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].NOVAMT);
                                    break;
                                case 11:
                                    if (data[i].DECAMT == null || data[i].DECAMT == "0" || data[i].DECAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "12";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].DECAMT);
                                    break;

                            }



                            if (iszero == false) { query.Append(sql); }


                        }
                    }

                    if (data[i].TYPE == "REA")
                    {
                        for (int j = 0; j < 12; j++)
                        {
                            iszero = false;

                            sql = $@"INSERT INTO JC_BUDGHIST(JOBCODE,JC_BUDGTYPE,ENTITYID,JC_PHASECODE,JC_COSTLIST,JC_COSTCODE,PERIOD,JC_BUDGITEM,DOCREFNO,UPDATEDT,UPDATENOTE,UPDATEAMT,UPDATETYPE,LASTDATE,USERID) 
                              VALUES('@JOBCODE','@BUDGETTYPE','@ENTITYID','@PHASECODE','@COSTLIST','@COSTCODE','@PERIOD',1,0,getdate(),'Reallocation',@AMOUNT,'REA',getdate(),'@USERID');";
                            sql = sql.Replace("@JOBCODE", data[i].JOBCODE);
                            sql = sql.Replace("@BUDGETTYPE", data[i].BUDGETTYPE);
                            sql = sql.Replace("@ENTITYID", data[i].ENTITYID);
                            sql = sql.Replace("@PHASECODE", data[i].PHASECODE);
                            sql = sql.Replace("@COSTLIST", data[i].COSTLIST);
                            sql = sql.Replace("@COSTCODE", data[i].COSTCODE);
                            sql = sql.Replace("@USERID", data[i].USERID);

                            switch (j)
                            {
                                case 0:
                                    if (data[i].JANAMT == null || data[i].JANAMT == "0" || data[i].JANAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "01";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].JANAMT);
                                    break;
                                case 1:
                                    if (data[i].FEBAMT == null || data[i].FEBAMT == "0" || data[i].FEBAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "02";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].FEBAMT);
                                    break;
                                case 2:
                                    if (data[i].MARAMT == null || data[i].MARAMT == "0" || data[i].MARAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "03";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].MARAMT); 
                                    break;
                                case 3:
                                    if (data[i].APRAMT == null || data[i].APRAMT == "0" || data[i].APRAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "04";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].APRAMT);
                                    break;
                                case 4:
                                    if (data[i].MAYAMT == null || data[i].MAYAMT == "0" || data[i].MAYAMT == "") { iszero = true; }
                                    period = data[i].YEAR + "05";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].MAYAMT);
                                    break;
                                case 5:
                                    if (data[i].JUNAMT == null || data[i].JUNAMT == "0" || data[i].JUNAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "06";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].JUNAMT);
                                    break;
                                case 6:
                                    if (data[i].JULAMT == null || data[i].JULAMT == "0" || data[i].JULAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "07";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].JULAMT);
                                    break;
                                case 7:
                                    if (data[i].AUGAMT == null || data[i].AUGAMT == "0" || data[i].AUGAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "08";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].AUGAMT);
                                    break;
                                case 8:
                                    if (data[i].SEPAMT == null || data[i].SEPAMT == "0" || data[i].SEPAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "09";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].SEPAMT);
                                    break;
                                case 9:
                                    if (data[i].OCTAMT == null || data[i].OCTAMT == "0" || data[i].OCTAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "10";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].OCTAMT);
                                    break;
                                case 10:
                                    if (data[i].NOVAMT == null || data[i].NOVAMT == "0" || data[i].NOVAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "11";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].NOVAMT);
                                    break;
                                case 11:
                                    if (data[i].DECAMT == null || data[i].DECAMT == "0" || data[i].DECAMT == "") { iszero = true; };
                                    period = data[i].YEAR + "12";
                                    sql = sql.Replace("@PERIOD", period);
                                    sql = sql.Replace("@AMOUNT", data[i].DECAMT);
                                    break;

                            }



                            if (iszero == false) { query.Append(sql); }


                        }
                    }

                    
                    data[i].UpdateQuery = query.ToString();

                }
            }

            //insert the records
            if (status)
            {
                using (_cn)
                {
                    //Open the database
                    try
                    {
                        _cn.Open();
                    }
                    catch (SqlException ex)
                    {
                        status = false;
                        LastActionMessage = $"Error connecting to the database.";
                        LastActionSucessFul = false;
                        MoreInfoMessage = ex.Message;
                        MoreInfoSource = "MRIDB.UploadJCBudget()";
                        Serilog.Log.Error(ex.Message);
                    }

                    using (var transaction = _cn.BeginTransaction())
                    {
                        try
                        {
                            foreach (var q in data)
                            {
                                rowno++;
                                runsql = q.UpdateQuery;
                                _cn.Execute(runsql, q, transaction);
                            }


                            transaction.Commit();
                            LastActionSucessFul = true;
                            LastActionMessage = $"{data.Count} rows imported. ";
                            return status;
                        }
                        catch (SqlException ex)
                        {
                            runsql += Environment.NewLine;
                            transaction.Rollback();
                            status = false;
                            if (ex.Message.IndexOf("Violation of PRIMARY KEY constraint") >= 0)
                                LastActionMessage = $"File not Imported: Row {rowno} could not be saved beacuse it already exists";
                            else
                                LastActionMessage = $"File not Imported: Error saving row {rowno}";
                            LastActionSucessFul = false;
                            MoreInfoMessage = ex.Message;
                            MoreInfoSource = "MRIDB.UploadJCBudget()";
                            MoreInfoData = runsql;
                            Serilog.Log.Error(ex.Message + "\n" + runsql);
                        }
                    }
                }
            }
            return status;

        }

        public bool UploadJournal(List<MRIJournal> data, string UserId, bool keepGLRefs)
        {
            LogContext.PushProperty("Method", System.Reflection.MethodBase.GetCurrentMethod().Name);
            Serilog.Log.Information("Uploading Journal");
            bool status = true;
            string sql = "";
            string starting_ref = "0";
            int ref_count = 0;
            int mriseq = 0;
            int reflen = 0;
            int rowno = 1;
            //Get LastUsed from MRISEQ
            try
            {
                mriseq = _cn.Query<int>("select lastused from mriseq where seqid='JOURNAL'").FirstOrDefault();
            }
            catch (SqlException ex)
            {
                status = false;
                LastActionMessage = $"Can not get JOURNAL sequence number from MRISEQ";
                LastActionSucessFul = false;
                MoreInfoMessage = ex.Message;
                MoreInfoSource = "MRIDB.UploadJOurnal()";
                Serilog.Log.Error(ex.Message);
            }

            //Get the Len of JOURNAL.REF
            if (status)
            {
                try
                {
                    reflen = _cn.Query<int>("select FLDLENGTH from MRIField where tablename='journal' and FIELDNAME = 'REF'").FirstOrDefault();
                    starting_ref = (mriseq + 1).ToString();
                }
                catch (SqlException ex)
                {
                    status = false;
                    LastActionMessage = $"Can not get JOURNAL sequence number from MRISEQ";
                    LastActionSucessFul = false;
                    MoreInfoMessage = ex.Message;
                    MoreInfoSource = "MRIDB.UploadJOurnal()";
                    Serilog.Log.Error(ex.Message);
                }
            }

            //Adjust the REFS if necessary
            var jerefs = data.Select(a => a.REF).Distinct().ToList();
            foreach (var j in jerefs)
            {
                mriseq++;
                ref_count++;
                for (int i = 0; i < data.Count(); i++)
                {
                    if (keepGLRefs && i == 0)
                        starting_ref = j;
                    if (data[i].REF == j)
                    {
                        if (!keepGLRefs)
                        {
                            data[i].REF = mriseq.ToString().PadRight(reflen, '0');
                        }
                        data[i].USERID = UserId;
                        data[i].LASTDATE = DateTime.Now.ToString();
                    }
                }
            }

            decimal roundAmt;
            for(int i = 0; i < data.Count; i++)
            {
                roundAmt= Math.Round(Convert.ToDecimal(data[i].AMT),2);
                data[i].AMT = roundAmt.ToString();
            }

            //Create the queries
            if (status)
            {
                for (int i = 0; i < data.Count; i++)
                {
                    StringBuilder query = new StringBuilder();

                    int x = 0;
                    query.Append($"INSERT INTO {data[0].TableName} (");
                    foreach (var a in data[i].GetType().GetProperties())
                    {
                        if (data[i].ToString() != "" && a.Name != "SetProperty" && a.Name != "GetProperty" && a.Name != "TableName" && a.Name != "UpdateQuery" && a.Name != "LineNumber")
                        {
                            x++;
                            if (x > 1)
                                query.Append(",");
                            query.Append(a.Name);
                        }
                    }
                    query.Append(") VALUES (");


                    //add the parameters
                    x = 0;
                    foreach (var a in data[0].GetType().GetProperties())
                    {
                        if (data[i].ToString() != "" && a.Name != "SetProperty" && a.Name != "GetProperty" && a.Name != "TableName" && a.Name != "UpdateQuery" && a.Name != "LineNumber")
                        {
                            x++;
                            if (x > 1)
                                query.Append(",");
                            query.Append("@" + a.Name);
                        }
                    }
                    query.Append(")");
                    data[i].UpdateQuery = query.ToString();
                }
            }

            //insert the records
            if (status)
            {
                using (_cn)
                {
                    //Open the database
                    try
                    {
                        _cn.Open();
                    }
                    catch (SqlException ex)
                    {
                        status = false;
                        LastActionMessage = $"Error connecting to the database.";
                        LastActionSucessFul = false;
                        MoreInfoMessage = ex.Message;
                        MoreInfoSource = "MRIDB.UploadJOurnal()";
                        Serilog.Log.Error(ex.Message);
                    }

                    using (var transaction = _cn.BeginTransaction())
                    {
                        try
                        {
                            foreach (var q in data)
                            {
                                rowno++;
                                sql = q.UpdateQuery;
                                _cn.Execute(sql, q, transaction);
                                Serilog.Log.Information($"Inserted row {rowno}");
                            }

                            if (!keepGLRefs)
                            {
                                _cn.Execute($"update MRISEQ set lastused=@x where seqid='JOURNAL'", new { x = mriseq }, transaction);
                            }
                            transaction.Commit();
                            LastActionSucessFul = true;
                            LastActionMessage = $"{data.Count} rows imported into {ref_count} journal {(ref_count == 1 ? "entry" : "entries")}.  The {(ref_count == 1 ? "" : "first ")}reference number is {starting_ref}";
                            return status;
                        }
                        catch (SqlException ex)
                        {
                            transaction.Rollback();
                            status = false;
                            if (ex.Message.IndexOf("Violation of PRIMARY KEY constraint") >= 0)
                                LastActionMessage = $"File not Imported: Row {rowno} could not be saved beacuse it already exists";
                            else
                                LastActionMessage = $"File not Imported: Error saving row {rowno}";
                            LastActionSucessFul = false;
                            MoreInfoMessage = ex.Message;
                            MoreInfoSource = "MRIDB.UploadJOurnal()";
                            MoreInfoData = sql;
                            Serilog.Log.Error(ex.Message + "\n" + sql);
                        }
                    }
                }
            }
            return status;
        }
    }
}
