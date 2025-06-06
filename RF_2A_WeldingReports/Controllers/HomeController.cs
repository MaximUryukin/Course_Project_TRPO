using ExportToExcel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RF_2A_WeldingReports.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace RF_2A_WeldingReports.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly BekoLLCSQLContext _context;
        private readonly HRM83Context _hRM83Context;

        public HomeController(ILogger<HomeController> logger, BekoLLCSQLContext context, HRM83Context context83)
        {
            _logger = logger;
            _context = context;
            _hRM83Context = context83;
        }


        // Пользователь, работающий в данный момент.
        private string UserName => HttpContext.User.Identity.Name?.Split('\\').Last().ToUpper();

        // Роль текущего пользователя.
        private Role CurrentRole
        {
            get
            {
                var roles = (HttpContext.RequestServices.GetService(typeof(IOptions<List<User>>)) as IOptions<List<User>>).Value;
                if (roles.Any(x => x.Id.ToUpper().Equals(UserName)))
                {
                    return roles.Where(x => x.Id.Equals(UserName)).OrderByDescending(x => (int)x.Role).First().Role;
                }
                return Role.None;
            }
        }

       
        public IActionResult Index()
        {
            if (CurrentRole == Role.None) return View("NoAccess");
            return View();
        }

        
        private async Task<List<OperatorLogin>> GetListOperatorLogins(string gDateBegin, string gDateEnd)
        {
            DateTime dateBegin = new(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day);
            DateTime dateEnd = DateTime.Now;
            if (!string.IsNullOrEmpty(gDateBegin)) dateBegin = DateTime.Parse(gDateBegin);
            if (!string.IsNullOrEmpty(gDateEnd)) dateEnd = DateTime.Parse(gDateEnd);

            ViewBag.dateBegin = dateBegin.ToString("yyyy-MM-dd HH:mm").Replace(' ', 'T');
            ViewBag.dateEnd = dateEnd.ToString("yyyy-MM-dd HH:mm").Replace(' ', 'T');
            var listLogins = await _context.OperatorLogins.Where(
                            t => t.LoginTime > dateBegin && t.LoginTime < dateEnd &&
                            t.Line == 1 && (t.Station == 2 || t.Station == 3 || t.Station == 18 || t.Station == 19)).ToListAsync();
            foreach (var login in listLogins)
            {
                login.FIO = _hRM83Context.TransportEmpls.Where(t =>
                                t.PNo.Length >= 8 &&
                                t.PNo.Substring(2, 6) == login.OperatorId.Substring(2, 6))
                            .Select(t => t.Fio).FirstOrDefault();
            }
            return listLogins;
        }

        public async Task<IActionResult> OperatorLogins(string gDateBegin, string gDateEnd)
        {
            if (CurrentRole == Role.None) return View("NoAccess");
            //"2021-10-25T21:40"
            try
            {
                var result = await GetListOperatorLogins(gDateBegin, gDateEnd);
                if (result.Count == 0)
                {
                    ModelState.AddModelError("", "За указанный период нет записей.");                                        
                }
                return View(result);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorModule = "OperatorLogins";
                ViewBag.ErrorMessage = ex.Message;
                return View("ErrorDB");
            }
        }

        [HttpGet]
        public IActionResult SerialReport()
        {
            if (CurrentRole == Role.None) return View("NoAccess");
            return View();
        }

        private BarcodeDetail GetBarcodeDetail(BarcodeDetail barcodeDetail)
        {            
            string product = barcodeDetail.Barcode[..10];
            string serial = barcodeDetail.Barcode[10..];
            List<Fixedbarcode> timesWent = new();

            timesWent = _context.Fixedbarcodes.Where(t => t.Location == 2 && t.Product == product && t.Serial == serial).ToList();
            if (timesWent.Count >= 0)
            {
                barcodeDetail.ModelShortName = _context.Products.Where(t => t.Product1 == product).Select(t => t.Shortname).FirstOrDefault();
                barcodeDetail.Items = new();
                foreach (var item in timesWent)
                {
                    BarcodeDetailItem barcodeDetailItem = new()
                    {
                        DateTime = item.Time,
                        OperatorLoginList = new()
                    };


                    var operators = _context.OperatorLogins.Where(t =>
                                    (t.LoginTime < item.Time && item.Time < t.LogoutTime ||      //если оператор уже разлогинился
                                    t.LoginTime < item.Time && t.LogoutTime == null) &&         //если оператор ещё не разлогинился
                                    t.Line == 1 && (t.Station == 2 || t.Station == 3 || t.Station == 18 || t.Station == 19))
                               .OrderBy(t => t.WeldingPoints).ToList();

                    foreach (var oper in operators)
                    {
                        OperatorLogin operatorLogin = new();
                        operatorLogin = oper;
                        operatorLogin.FIO = _hRM83Context.TransportEmpls.Where(t =>
                                    t.PNo.Length >= 8 &&
                                    t.PNo.Substring(2, 6) == oper.OperatorId.Substring(2, 6))
                                .Select(t => t.Fio).FirstOrDefault();
                        barcodeDetailItem.OperatorLoginList.Add(operatorLogin);
                    }
                    barcodeDetail.Items.Add(barcodeDetailItem);
                }
            }
            return barcodeDetail;
        }

        [HttpPost]
        public IActionResult SerialReport(BarcodeDetail barcodeDetail)
        {
            if (CurrentRole == Role.None) return View("NoAccess");
            //7389010004211029531001 zero
            //7388010010211090171001 one 
            //7386710003211000051001 two
            //7387010007211002160901 three

            if (!ModelState.IsValid)
            {
                //если не сработали скрипты
                return View(barcodeDetail);
            }

            //здесь у нас есть корректный баркод
            //проверим проходил ли он станцию "2" - первая пайка
            try
            {
                barcodeDetail = GetBarcodeDetail(barcodeDetail);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorModule = "SerialReport";
                ViewBag.ErrorMessage = ex.Message;
                return View("ErrorDB");
            }
            if (barcodeDetail.Items.Count == 0)
            {
                ModelState.AddModelError("Barcode", "Холодильник с данным серийным номером не проходил точки пайки.");
                return View(barcodeDetail);
            }
            return View(barcodeDetail);
        }

        public async Task<IActionResult> OperatorLoginToExcel(string gDateBegin, string gDateEnd)
        {
            if (CurrentRole == Role.None) return View("NoAccess");
            List<OperatorLogin> loginList = new();
            try
            {
                loginList = await GetListOperatorLogins(gDateBegin, gDateEnd);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorModule = "OperatorLoginToExcel";
                ViewBag.ErrorMessage = ex.Message;
                return View("ErrorDB");
            }

            if (loginList.Count == 0)
            {
                ModelState.AddModelError("", "За указанный период нет записей для экспорта");
                return View("OperatorLogins",loginList);
            }

            var path = Path.GetTempPath();
            var tableName = "OperatorLoginsExport.xlsx";

            loginList.ToTable()
                .AddColumn(t => t.LocStation, dataType: typeof(string))
                .AddColumn(t => t.Station, dataType: typeof(string))
                .AddColumn(t => t.OperatorId, dataType: typeof(string))
                .AddColumn(t => t.FIO, dataType: typeof(string))
                .AddColumn(t => t.LoginTime, dataType: typeof(DateTime), format: "yyyy.MM.dd HH.mm.ss")
                .AddColumn(t => t.LogoutTime, dataType: typeof(DateTime), format: "yyyy.MM.dd HH.mm.ss")
                .AddColumn(t => t.WeldingPoints, dataType: typeof(string))
                .GenerateTable(path, tableName);
            var file = $"{path}\\{tableName}";
            var bytes = System.IO.File.ReadAllBytes(file);
            System.IO.File.Delete(file);
            return File(bytes, "application/octet-stream", $"EXPORT OperatorLogins {DateTime.Now:dd.MM.yyyy (HH.mm.ss)}.xlsx");
        }

        public IActionResult SerialReportToExcel(string barcode)
        {
            if (CurrentRole == Role.None) return View("NoAccess");
            BarcodeDetail barcodeDetail = new() { Barcode = barcode };
            var results = new List<ValidationResult>();
            Validator.TryValidateObject(barcodeDetail, new ValidationContext(barcodeDetail), results);
            if (results.Count > 0)
            {
                ModelState.AddModelError("Barcode", results[0].ErrorMessage + "\n и нажмите кнопку \"Применить\"");
                return View("SerialReport", barcodeDetail);
            }
            List<ExportReportSerial> export = new();

            try
            {
                barcodeDetail = GetBarcodeDetail(barcodeDetail);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorModule = "SerialReportToExcel";
                ViewBag.ErrorMessage = ex.Message;
                return View("ErrorDB");
            }


            export.Add(new ExportReportSerial { Barcode = "'" + barcodeDetail.Barcode, OperLogin = new() });
            int rowCount = 0;
            foreach (var item in barcodeDetail.Items)
            {
                int i = 0;
                foreach (var operL in item.OperatorLoginList)
                {
                    export.Add(new ExportReportSerial
                    {
                        Barcode = rowCount++ == 0 ? "Модель " + barcodeDetail.ModelShortName : "",
                        WeldingTime = i++ == 0 ? item.DateTime : null,
                        OperLogin = operL,
                    });
                }
                export.Add(new ExportReportSerial { OperLogin = new(),
                    WeldingTime = item.OperatorLoginList?.Count == 0 ? item.DateTime : null });
            }

                    
            //сам экспорт
            var path = Path.GetTempPath();
            var tableName = "SerialReportExport.xlsx";
            TableCreator.ToTable(export)
                .AddColumn(t => t.Barcode, dataType: typeof(string))
                .AddColumn(t => t.WeldingTime, dataType: typeof(DateTime), format: "yyyy.MM.dd HH.mm.ss")
                .AddColumn(t => t.OperLogin.WeldingPoints, dataType: typeof(string))
                .AddColumn(t => t.OperLogin.FIO, dataType: typeof(string))
                .AddColumn(t => t.OperLogin.OperatorId, dataType: typeof(string))
                .AddColumn(t => t.OperLogin.LoginTimeV, dataType: typeof(DateTime), format: "yyyy.MM.dd HH.mm.ss")
                .AddColumn(t => t.OperLogin.LogoutTime, dataType: typeof(DateTime), format: "yyyy.MM.dd HH.mm.ss")
                .GenerateTable(path, tableName);
            var file = $"{path}\\{tableName}";
            var bytes = System.IO.File.ReadAllBytes(file);
            System.IO.File.Delete(file);
            return File(bytes, "application/octet-stream", $"Weldings report " + barcode + ".xlsx");
        }
               

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

}
