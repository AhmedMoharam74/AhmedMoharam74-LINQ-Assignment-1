using System.Globalization;
using LmsLinq.Data;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Console.OutputEncoding = System.Text.Encoding.UTF8;

var db = LmsDb.CreateSeeded(seed: 42);
var today = new DateTime(2026, 3, 15);
const string CurrentTerm = "2026-SPRING";
const byte Enrolled = 1, Waitlist = 4, Absent = 2, Late = 3;

// Q01 - Students admitted in 2025, inactive for 30+ days or never logged in
var inactiveMethod = db.StudentList
    .Where(student => student.AdmissionDate.Year == 2025
        && (student.User.LastLoginAtUtc == null
            || student.User.LastLoginAtUtc <= today.AddDays(-30)))
    .OrderBy(student => student.User.LastLoginAtUtc)
    .Select(student => $"{student.StudentNumber} {student.User.FirstName} {student.User.LastName} last login: {student.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"}");

var inactiveQuery =
    from student in db.StudentList
    where student.AdmissionDate.Year == 2025
        && (student.User.LastLoginAtUtc == null
            || student.User.LastLoginAtUtc <= today.AddDays(-30))
    orderby student.User.LastLoginAtUtc
    select $"{student.StudentNumber} {student.User.FirstName} {student.User.LastName} last login: {student.User.LastLoginAtUtc?.ToString("yyyy-MM-dd") ?? "never"}";

Print("Q01 (method syntax)", inactiveMethod);
Print("Q01 (query syntax)", inactiveQuery);


// Q02 - Lessons of the first module of CS101
var lessonsMethod = db.CourseList
    .Where(course => course.Code == "CS101")
    .SelectMany(course => course.Modules.OrderBy(module => module.SortOrder).Take(1))
    .SelectMany(module => module.Lessons)
    .OrderBy(lesson => lesson.SortOrder)
    .ToList();

var lessonsQuery = (
    from course in db.CourseList
    where course.Code == "CS101"
    from module in course.Modules
    where module.SortOrder == course.Modules.Min(other => other.SortOrder)
    from lesson in module.Lessons
    orderby lesson.SortOrder
    select lesson).ToList();

Print("Q02 (method syntax)", lessonsMethod.Select((lesson, index) => $"{index + 1}. {lesson.Title} ({lesson.EstimatedMinutes} min)"));
Console.WriteLine($"Total: {lessonsMethod.Sum(lesson => (int?)lesson.EstimatedMinutes ?? 0)} min");
Print("Q02 (query syntax)", lessonsQuery.Select((lesson, index) => $"{index + 1}. {lesson.Title} ({lesson.EstimatedMinutes} min)"));
Console.WriteLine($"Total: {lessonsQuery.Sum(lesson => (int?)lesson.EstimatedMinutes ?? 0)} min");

// Q03 - Sections this term with zero students
var emptySections = db.SectionList
    .Where(section => section.Term.TermCode == CurrentTerm && !section.Enrollments.Any())
    .OrderBy(section => section.SectionCode)
    .Select(section => $"{section.SectionCode} {section.Course.Title} (capacity {section.Capacity})");

Print("Q03", emptySections);

// Q04 - 5 most senior instructors in the SE department
var seniorInstructors = db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instructor => instructor.HireDate)
    .Take(5)
    .Select(instructor => $"{instructor.HireDate:yyyy-MM-dd} {instructor.User.FirstName} {instructor.User.LastName}, {instructor.AcademicTitle}");

Print("Q04", seniorInstructors);

// Q05 - "My week" for student S202500108
var myWeek = db.StudentList
    .Where(student => student.StudentNumber == "S202500108")
    .SelectMany(student => student.Enrollments)
    .Where(enrollment => enrollment.EnrollmentStatusId == Enrolled && enrollment.Section.Term.TermCode == CurrentTerm)
    .SelectMany(enrollment => enrollment.Section.MeetingSlots)
    .OrderBy(slot => "SMTWRF".IndexOf(slot.DayCode))
    .ThenBy(slot => slot.StartTime)
    .Select(slot => $"{slot.DayCode} {slot.StartTime:HH:mm}-{slot.EndTime:HH:mm} {slot.Section.Course.Code} {slot.Section.Course.Title} @ {slot.Section.Location}");

Print("Q05", myWeek);

// Q06 - Instructor EMP-2015-1000 sections, fullest first
var dashboard = db.InstructorList
    .Where(instructor => instructor.EmployeeNumber == "EMP-2015-1000")
    .SelectMany(instructor => instructor.SectionAssignments)
    .Select(assignment => assignment.Section)
    .Where(section => section.Term.StartDate <= DateOnly.FromDateTime(today)
        && section.Term.EndDate >= DateOnly.FromDateTime(today))
    .Select(section => new
    {
        section.SectionCode,
        section.Capacity,
        EnrolledCount = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == Enrolled),
        WaitlistCount = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == Waitlist)
    })
    .OrderByDescending(row => (double)row.EnrolledCount / row.Capacity)
    .Select(row => $"{row.SectionCode} {row.EnrolledCount}/{row.Capacity} ({100.0 * row.EnrolledCount / row.Capacity:F0}%) waitlist {row.WaitlistCount}");

Print("Q06", dashboard);

// Q07 - Total and largest payment per method
var paymentSummary = db.PaymentMethodList
    .Select(method => new
    {
        method.Name,
        Total = method.Payments.Sum(payment => payment.Amount),
        Largest = method.Payments.Max(payment => (decimal?)payment.Amount) ?? 0
    })
    .OrderByDescending(row => row.Total)
    .Select(row => $"{row.Name} {row.Total:N0} EGP largest {row.Largest:N0}");

Print("Q07", paymentSummary);

// Q08 - Instructors with no section this term
var freeInstructors = db.InstructorList
    .Where(instructor => !instructor.SectionAssignments.Any(assignment => assignment.Section.Term.TermCode == CurrentTerm))
    .Select(instructor => $"{instructor.Department.Code} {instructor.User.FirstName} {instructor.User.LastName} ({instructor.AcademicTitle})");

Print("Q08", freeInstructors);

// Q09 - Global search for "data", then the Courses tab
var searchResults = db.CourseList
    .Where(course => course.Title.Contains("data", StringComparison.OrdinalIgnoreCase))
    .Select(course => (object)course)
    .Concat(db.ProgramList.Where(program => program.Name.Contains("data", StringComparison.OrdinalIgnoreCase)))
    .Concat(db.DepartmentList.Where(department => department.Name.Contains("data", StringComparison.OrdinalIgnoreCase)))
    .ToList();

Console.WriteLine();
Console.WriteLine("=== Q09 ===");
Console.WriteLine($"{searchResults.Count} results; Courses tab:");
foreach (var line in searchResults.OfType<LmsLinq.Models.Course>().Select(course => $"{course.Code} {course.Title}"))
    Console.WriteLine(line);

// Q10 - Next student to promote from the waitlist
var promotions = db.SectionList
    .Where(section => section.Term.TermCode == CurrentTerm
        && section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == Enrolled) < section.Capacity)
    .Select(section => new
    {
        section.SectionCode,
        Next = section.Enrollments
            .Where(enrollment => enrollment.EnrollmentStatusId == Waitlist)
            .OrderBy(enrollment => enrollment.WaitlistPosition)
            .FirstOrDefault()
    })
    .Where(row => row.Next != null)
    .Select(row => $"{row.SectionCode}: promote {row.Next!.Student.StudentNumber} (waitlist #{row.Next.WaitlistPosition})");

Print("Q10", promotions);

// Q11 - Roster of CS101-T6-S1, page 2
var rosterPage = db.SectionList
    .Where(section => section.SectionCode == "CS101-T6-S1")
    .SelectMany(section => section.Enrollments)
    .Where(enrollment => enrollment.EnrollmentStatusId == Enrolled)
    .Select(enrollment => enrollment.Student.User)
    .OrderBy(user => user.LastName)
    .ThenBy(user => user.FirstName)
    .Skip(10)
    .Take(10)
    .Select(user => $"{user.LastName}, {user.FirstName}");

Console.WriteLine();
Console.WriteLine("=== Q11 ===");
Console.WriteLine(string.Join(" | ", rosterPage));

// Q12 - Invoice lines, paid and remaining
var requestedInvoices = db.InvoiceList
    .Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
    .ToList();

Print("Q12", requestedInvoices
    .SelectMany(invoice => invoice.Items)
    .Select(item => $"{item.Description} {item.LineAmount ?? item.Quantity * item.UnitPrice}"));
foreach (var invoice in requestedInvoices)
    Console.WriteLine($"Total {invoice.TotalAmount} Paid {invoice.PaidAmount} Remaining {invoice.TotalAmount - invoice.PaidAmount}");

// Q13 - Emails of students with unpaid invoices, in batches of 100
var emailBatches = db.InvoiceList
    .Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
    .Select(invoice => invoice.Student.User.Email)
    .Distinct()
    .OrderBy(email => email, StringComparer.Ordinal)
    .Chunk(100)
    .Select(batch => $"batch of {batch.Length}: {batch.First()} .. {batch.Last()}");

Print("Q13", emailBatches);

// Q14 - Courses student S202400059 can register next
var advice = db.StudentList
    .Where(student => student.StudentNumber == "S202400059")
    .Select(student => new
    {
        Program = student.Memberships.First(membership => membership.IsActive).Program,
        Passed = student.Enrollments
            .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
            .ToList()
    })
    .Select(row => new
    {
        row.Program.Code,
        PassedCount = row.Passed.Select(enrollment => enrollment.Section.CourseId).Distinct().Count(),
        Available = row.Program.ProgramCourses
            .Select(programCourse => programCourse.Course)
            .Where(course => course.IsActive
                && !row.Passed.Any(enrollment => enrollment.Section.CourseId == course.Id)
                && course.Prerequisites.All(prerequisite => row.Passed.Any(enrollment =>
                    enrollment.Section.CourseId == prerequisite.PrerequisiteCourseId
                    && enrollment.FinalScore >= prerequisite.MinimumGradePercent)))
            .OrderBy(course => course.Code)
            .Select(course => course.Code)
    })
    .Select(row => $"{row.Code}, passed {row.PassedCount} courses{Environment.NewLine}{string.Join(", ", row.Available)}");

Print("Q14", advice);

// Q15 - Probation students with at least one absence this term
var probationAbsences = db.StudentList
    .Where(student => student.CurrentGpa < 2.0m)
    .SelectMany(student => student.Enrollments
        .Where(enrollment => enrollment.EnrollmentStatusId == Enrolled
            && enrollment.Section.Term.TermCode == CurrentTerm
            && enrollment.AttendanceRecords.Any(record => record.AttendanceStatusId == Absent))
        .Select(enrollment => $"{student.StudentNumber} {student.CurrentGpa:F2} {enrollment.Section.Course.Code}"))
    .Distinct();

Print("Q15", probationAbsences);

// Q16 - Perfect attendance in 2025-SPRING
var perfectAttendance = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
        && enrollment.AttendanceRecords.Any()
        && enrollment.AttendanceRecords.Count == enrollment.Section.AttendanceSessions.Count
        && enrollment.AttendanceRecords.All(record => record.AttendanceStatus.CountsAsPresent
            && record.AttendanceStatusId != Late
            && record.MinutesLate == 0))
    .Select(enrollment => $"{enrollment.Student.StudentNumber} {enrollment.Section.Course.Code} ({enrollment.AttendanceRecords.Count} sessions)");

Print("Q16", perfectAttendance);

// Q17 - At-risk students: low GPA, enrolled now, still owe money
var atRisk = db.StudentList
    .Where(student => student.CurrentGpa < 2.0m
        && student.Enrollments.Any(enrollment => enrollment.EnrollmentStatusId == Enrolled
            && enrollment.Section.Term.TermCode == CurrentTerm))
    .Select(student => new
    {
        student.StudentNumber,
        student.CurrentGpa,
        Debt = student.Invoices.Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
    })
    .Where(row => row.Debt > 0)
    .OrderBy(row => row.CurrentGpa)
    .ThenByDescending(row => row.Debt)
    .Select(row => $"{row.StudentNumber} GPA {row.CurrentGpa:F2} owes {row.Debt}");

Print("Q17", atRisk);

// Q18 - 5 hardest courses of 2025-SPRING
var hardestCourses = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING" && enrollment.FinalScore != null)
    .GroupBy(enrollment => enrollment.Section.Course.Code)
    .Select(courseGroup => new
    {
        Code = courseGroup.Key,
        Average = courseGroup.Average(enrollment => enrollment.FinalScore!.Value),
        Lowest = courseGroup.Min(enrollment => enrollment.FinalScore!.Value),
        Highest = courseGroup.Max(enrollment => enrollment.FinalScore!.Value)
    })
    .OrderBy(row => row.Average)
    .Take(5)
    .Select(row => $"{row.Code} avg {row.Average:F2} min {row.Lowest:F2} max {row.Highest:F2}");

Print("Q18", hardestCourses);

// Q19 - Transcript of S202300178
var transcript = db.StudentList
    .Where(student => student.StudentNumber == "S202300178")
    .SelectMany(student => student.Enrollments)
    .Where(enrollment => enrollment.FinalGrade != null)
    .OrderBy(enrollment => enrollment.Section.Term.StartDate)
    .ThenBy(enrollment => enrollment.Section.Course.Code)
    .ToList();

Print("Q19", transcript.Select(enrollment => $"{enrollment.Section.Term.TermCode} {enrollment.Section.Course.Code} {enrollment.FinalGrade} {enrollment.Section.Course.CreditHours:0.#}h"));
Console.WriteLine($"Credits earned: {transcript.Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore).Sum(enrollment => enrollment.Section.Course.CreditHours):0.#} | Last term studied: {transcript.LastOrDefault()?.Section.Term.TermCode ?? "none"}");

// Q20 - Courses that need an extra section
var needExtraSection = db.CourseList
    .Select(course => new
    {
        course.Code,
        Sections = course.Sections.Where(section => section.Term.TermCode == CurrentTerm).ToList()
    })
    .Where(row => row.Sections.Any()
        && row.Sections.All(section => section.Enrollments.Count(enrollment => enrollment.EnrollmentStatusId == Enrolled) >= 0.8 * section.Capacity)
        && row.Sections.Any(section => section.Enrollments.Any(enrollment => enrollment.EnrollmentStatusId == Waitlist)))
    .Select(row => $"{row.Code}: {row.Sections.Count} sections");

Print("Q20", needExtraSection);

static void Print(string title, IEnumerable<string> lines)
{
    Console.WriteLine();
    Console.WriteLine($"=== {title} ===");
    foreach (var line in lines)
        Console.WriteLine(line);
}