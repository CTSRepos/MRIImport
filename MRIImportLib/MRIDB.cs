using System;
using System.Collections.Generic;
using MRILib.Models;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;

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
        private MRILib.MRILog _logger { get; set; }
        public MRIDB(string ConnectionString, MRILib.MRILog logger)
        {

            _ConnectionString = ConnectionString;
            _cn = new SqlConnection(_ConnectionString);
            _logger = logger;
            
            _logger.Information("Creating MRIDB");
        }

        public List<MRIEntity> GetMRIEntityList()
        {
            
            _logger.Information("GetMRIEntityList()");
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
                _logger.Error(ex.Message, sql);
            }
            _logger.Information("Leaving GetMRIEntityList()");
            return list;
        }

        public List<MRIGLAccount> GetMRIAccountList()
        {
            _logger.Information("GetMRIAccountList()");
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
                _logger.Error(ex.Message, sql);
            }

            _logger.Information("Leaving GetMRIAccountList()");

            return list;
        }

        public List<MRIDepartment> GetMRIDepartmentList()
        {
            _logger.Information("GetMRIDepartmentList()");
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
                _logger.Error(ex.Message, sql);
            }
            _logger.Information("Leaving GetMRIDepartmentList()");
            return list;
        }

        public List<MRIBudgetType> GetMRIBudgetTypeList()
        {
            _logger.Information("GetMRIBudgetTypeList()");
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
            _logger.Information("Leaving GetMRIBudgetTypeList()");
            return list;
        }

        public List<MRIBasis> GetMRIBasisList()
        {
            _logger.Information("GetMRIBasisList()");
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
            _logger.Information("Leaving GetMRBasisList()");
            return list;
        }

        public List<MRIJob> GetMRIJobLIst()
        {
            _logger.Information("GetMRIJobList()");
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
            _logger.Information("Leaving GetMRIJobList()");
            return list;
        }

        public List<MRIBuilding> GetMRIBuildingList()
        {
            _logger.Information("GetMRIBuildingList()");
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
            _logger.Information("Leaving GetMRIBuildingList()");
            return list;
        }

        public List<MRIIncomeCategory> GetMRIIncomeCategoryList()
        {
            _logger.Information("GetMRIIncomeCategoryList()");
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
            _logger.Information("Leaving GetMRIIncomeCategoryList()");
            return list;
        }


        public List<MRILease> GetMRILeaseList()
        {
            _logger.Information("GetMRILeaseList()");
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
            _logger.Information("Leaving GetMRILeaseList()");
            return list;
        }

        public bool UploadCMBatch(List<MRICMMisc> data, string userId, string batchdate, string descrptn)
        {
            _logger.Information("UploadJournal()");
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
                        }


                    }

                }
            }

            return status;
        }

        public bool UploadBudget(List<MRIBudget> data, string UserId, bool updateBudget)
        {
            _logger.Information("UploadJournal()");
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
                        }
                    }
                }
            }
            return status;

        }
        public bool UploadJournal(List<MRIJournal> data, string UserId, bool keepGLRefs)
        {
            _logger.Information("UploadJournal()");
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
                        MoreInfoSource = "MRIDB.UploadJOurnal()";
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
                                _logger.Information($"Inserted row {rowno}");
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
                        }
                    }
                }
            }
            return status;
        }
    }
}
