using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace MRILib.Models
{
    public class MRIJournal : IMRITable
    {
        public string TableName { get; set; } = "JOURNAL";
        public int LineNumber { get; set; }
        public string UpdateQuery { get; set; } 
        public void SetProperty(string propertyName, string value, int row, int coll)
        {
            Type myType = typeof(MRIJournal);
            PropertyInfo myPropInfo = myType.GetProperty(propertyName);
            myPropInfo.SetValue(this, value, null);
        }

        public string GetProperty(string propertyName)
        {
            var properties = typeof(MRIJournal)
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                if (property.Name == propertyName && property.CanRead)
                    return property.GetValue(this, null).ToString();
            }

            throw new ArgumentException("Can't find property");
        }

        public string PERIOD { get; set; } 
        public string REF { get; set; } 
        public string SOURCE { get; set; } 
        public string SITEID { get; set; } 
        public string ITEM { get; set; } 
        public string ENTITYID { get; set; } 
        public string ACCTNUM { get; set; } 
        public string DEPARTMENT { get; set; } 
        public string JOBCODE { get; set; } 
        public string AMT { get; set; } 
        public string DESCRPN { get; set; } 
        public string ENTRDATE { get; set; } 
        public string REVERSAL { get; set; } 
        public string STATUS { get; set; } 
        public string OEXCHGREF { get; set; } 
        public string BASIS { get; set; } 
        public string LASTDATE { get; set; } 
        public string USERID { get; set; } 
        public string OCURRCODE { get; set; } 
        public string OAMT { get; set; } 
        public string REVREF { get; set; } 
        public string INTENTENTRY { get; set; } 
        public string INTENTTYPE { get; set; } 
        public string CJEGRPID { get; set; } 
        public string CJEID { get; set; } 
        public string DESTITEM { get; set; } 
        public string AUDITFLAG { get; set; } 
        public string REVENTRY { get; set; } 
        public string REVPRD { get; set; } 
        public string REVITEM { get; set; } 
        public string OWNERTAX { get; set; } 
        public string OWNPCTCALC { get; set; } 
        public string JC_PHASECODE { get; set; } 
        public string JC_COSTLIST { get; set; } 
        public string JC_COSTCODE { get; set; } 
        public string CATEGORY { get; set; } 
        public string BRSTATUS { get; set; } 
        public string OWNTBL { get; set; } 
        public string OWNYEAR { get; set; } 
        public string OWNNUM { get; set; } 
        public string CTRYTBL { get; set; } 
        public string CTRYYEAR { get; set; } 
        public string CTRYNUM { get; set; } 
        public string BANKRECID { get; set; } 
        public string ADDLDESC { get; set; } 
        public string INTERFACEID { get; set; } 
        public string INTFMARKER { get; set; } 
        public string LOANSTAT { get; set; } 
        public string USER_DEFINED_ID1 { get; set; } 
        public string USER_DEFINED_VAL1 { get; set; } 
        public string USER_DEFINED_ID2 { get; set; } 
        public string USER_DEFINED_VAL2 { get; set; } 
        public string USER_DEFINED_ID3 { get; set; } 
        public string USER_DEFINED_VAL3 { get; set; } 
        public string USER_DEFINED_ID4 { get; set; } 
        public string USER_DEFINED_VAL4 { get; set; } 
        public string USER_DEFINED_ID5 { get; set; } 
        public string USER_DEFINED_VAL5 { get; set; } 
        public string USER_DEFINED_ID6 { get; set; } 
        public string USER_DEFINED_VAL6 { get; set; } 
        public string USER_DEFINED_ID7 { get; set; } 
        public string USER_DEFINED_VAL7 { get; set; } 
        public string USER_DEFINED_ID8 { get; set; } 
        public string USER_DEFINED_VAL8 { get; set; } 
        public string USER_DEFINED_ID9 { get; set; } 
        public string USER_DEFINED_VAL9 { get; set; } 
        public string USER_DEFINED_ID10 { get; set; } 
        public string USER_DEFINED_VAL10 { get; set; } 
        public string ASSETCLASS { get; set; } 
        public string ASSETCODE { get; set; } 
        public string ASSETSTATUS { get; set; } 
        public string SCDATE { get; set; } 
        public string SCTODATE { get; set; } 
        public string CASHGROUP { get; set; } 
        public string TAXGROUPID { get; set; } 
        public string RPTRUNID { get; set; } 
        public string FUNCURRAMT { get; set; } 
        public string USER_DEFINED_ID11 { get; set; } 
        public string USER_DEFINED_VAL11 { get; set; } 
        public string USER_DEFINED_ID12 { get; set; } 
        public string USER_DEFINED_VAL12 { get; set; } 
        public string USER_DEFINED_ID13 { get; set; } 
        public string USER_DEFINED_VAL13 { get; set; } 
        public string USER_DEFINED_ID14 { get; set; } 
        public string USER_DEFINED_VAL14 { get; set; } 
        public string USER_DEFINED_ID15 { get; set; } 
        public string USER_DEFINED_VAL15 { get; set; } 
        public string USER_DEFINED_ID16 { get; set; } 
        public string USER_DEFINED_VAL16 { get; set; } 
        public string USER_DEFINED_ID17 { get; set; } 
        public string USER_DEFINED_VAL17 { get; set; } 
        public string USER_DEFINED_ID18 { get; set; } 
        public string USER_DEFINED_VAL18 { get; set; } 
        public string USER_DEFINED_ID19 { get; set; } 
        public string USER_DEFINED_VAL19 { get; set; } 
        public string USER_DEFINED_ID20 { get; set; } 
        public string USER_DEFINED_VAL20 { get; set; }
        public string BALFOR { get; set; } = "N";


    }

}
