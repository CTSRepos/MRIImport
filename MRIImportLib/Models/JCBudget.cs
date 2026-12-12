using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace MRILib.Models
{
    public class JCBudget : IMRITable
    {

        public string TableName { get { return "JC_BUDGDETL"; } }

        public string GetProperty(string propertyName)
        {
            var properties = typeof(JCBudget)
                    .GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var property in properties)
            {
                if (property.Name == propertyName && property.CanRead)
                    return property.GetValue(this, null).ToString();
            }

            throw new ArgumentException("Can't find property");
        }

        public void SetProperty(string propertyName, string value, int row, int col)
        {
            Type myType = typeof(JCBudget);
            PropertyInfo myPropInfo = myType.GetProperty(propertyName);
            myPropInfo.SetValue(this, value, null);
        }

        public string JOBCODE { get; set; }

        public string BUDGETTYPE { get; set; }

        public string ENTITYID { get; set; }

        public string PHASECODE { get; set; }

        public string COSTLIST { get; set; }

        public string COSTCODE { get; set; }

        public string TYPE { get; set; }

        public string YEAR { get; set; }

        public string JANAMT { get; set; }


        public string FEBAMT { get; set; }


        public string MARAMT { get; set; }


        public string APRAMT { get; set; }


        public string MAYAMT { get; set; }


        public string JUNAMT { get; set; }


        public string JULAMT { get; set; }


        public string AUGAMT { get; set; }


        public string SEPAMT { get; set; }


        public string OCTAMT { get; set; }


        public string NOVAMT { get; set; }


        public string DECAMT { get; set; }


        public string USERID { get; set; }

        public string LASTDATE { get; set; }

        public string UpdateQuery { get; set; }

        public int LineNumber { get; set; }

        


    }
}
