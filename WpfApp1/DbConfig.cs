using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfApp1
{
    public static class DbConfig
    {
        public const string ConnectionString =
            "data source=stud-mssql.sttec.yar.ru,38325;" +
            "initial catalog=user73_db;" +
            "user id=user73_db;password=user73;" +
            "trustservercertificate=True;" +
            "MultipleActiveResultSets=True;App=EntityFramework";
    }
}