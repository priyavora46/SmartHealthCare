using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web.Mvc;
using SmartHealthcare.Data;
using SmartHealthcare.Models;

namespace SmartHealthcare.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private ApplicationDbContext db = new ApplicationDbContext();

        // GET: Appointments
        public async Task<ActionResult> Index()
        {
            var appointments = await db.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .OrderByDescending(a => a.AppointmentTime)
                .ToListAsync();
            return View(appointments);
        }

        // GET: Appointments/Details/5
        public async Task<ActionResult> Details(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var appointment = await db.Appointments
                .Include(a => a.Doctor)
                .Include(a => a.Patient)
                .FirstOrDefaultAsync(a => a.AppointmentID == id);

            if (appointment == null) return HttpNotFound();

            return View(appointment);
        }

        // GET: Appointments/Create
        public async Task<ActionResult> Create()
        {
            // Get current logged-in user's email
            var userEmail = User.Identity.Name;

            // Find the patient record for this user
            var patient = await db.Patients.FirstOrDefaultAsync(p => p.Email == userEmail);

            if (patient == null)
            {
                TempData["Error"] = "Patient profile not found. Please complete your profile first.";
                return RedirectToAction("Index", "Home");
            }

            // Pass PatientID to the view (hidden)
            ViewBag.CurrentPatientID = patient.PatientID;

            // Populate doctor dropdown
            ViewBag.DoctorID = new SelectList(db.Doctors, "DoctorID", "FullName");

            return View();
        }

        // GET: Get Doctor Fees by DoctorID (AJAX endpoint)
        [HttpGet]
        public async Task<JsonResult> GetDoctorFees(int doctorId)
        {
            var doctor = await db.Doctors.FindAsync(doctorId);
            if (doctor != null)
            {
                return Json(new
                {
                    success = true,
                    doctorFee = doctor.DoctorFee,
                    reportFee = doctor.ReportFee
                }, JsonRequestBehavior.AllowGet);
            }
            return Json(new { success = false }, JsonRequestBehavior.AllowGet);
        }

        // POST: Appointments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(Appointment appointment)
        {
            // Remove validation for fields set programmatically
            ModelState.Remove("PatientEmail");
            ModelState.Remove("CreatedAt");

            if (ModelState.IsValid)
            {
                try
                {
                    // Link patient email
                    var patient = await db.Patients.FindAsync(appointment.PatientID);
                    if (patient != null)
                    {
                        appointment.PatientEmail = patient.Email;
                    }

                    // Get doctor fees
                    var doctor = await db.Doctors.FindAsync(appointment.DoctorID);
                    if (doctor != null)
                    {
                        appointment.DoctorFee = doctor.DoctorFee;
                        appointment.ReportFee = doctor.ReportFee;
                    }

                    appointment.Status = "Scheduled";
                    appointment.CreatedAt = DateTime.Now;

                    db.Appointments.Add(appointment);
                    await db.SaveChangesAsync();

                    TempData["Success"] = "Appointment booked successfully!";
                    return RedirectToAction("Index");
                }
                catch
                {
                    ViewBag.ErrorMessage = "Error booking appointment. Try again.";
                    ViewBag.DoctorID = new SelectList(db.Doctors, "DoctorID", "FullName", appointment.DoctorID);
                    return View(appointment);
                }
            }

            ViewBag.DoctorID = new SelectList(db.Doctors, "DoctorID", "FullName", appointment.DoctorID);
            return View(appointment);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
