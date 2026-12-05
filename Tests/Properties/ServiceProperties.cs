using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
    public class ServiceProperties
    {
      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public void Service_enroll_matches_direct_course_enrollment(Course templateCourse, Student[] students)
      {
         var repo = new EnrollmentRepository();
         var service = new EnrollmentService(repo);
         service.CreateCourse(templateCourse.Id, templateCourse.Capacity);

         var directCourse = new Course(templateCourse.Id, templateCourse.Capacity);

         foreach (var student in students)
         {
            bool serviceResult = service.Enroll(templateCourse.Id, student);
            bool directResult = directCourse.Enroll(student);

            serviceResult.Should().Be(directResult);
         }

         var storedCourse = repo.Get(templateCourse.Id);
         storedCourse.Students.Should().BeEquivalentTo(directCourse.Students);
         storedCourse.FreeSeats.Should().Be(directCourse.FreeSeats);
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public void Total_enrollments_equals_sum_of_student_courses(
            Course[] rawCourses, Student[] students)
      {
         var repo = new EnrollmentRepository();
         var service = new EnrollmentService(repo);

         var uniqueCourses = rawCourses.DistinctBy(c => c.Id).ToList();
         foreach (var c in uniqueCourses)
         {
            service.CreateCourse(c.Id, c.Capacity);
         }

         if (uniqueCourses.Count > 0)
         {
            for (int i = 0; i < students.Length; i++)
            {
               var targetCourse = uniqueCourses[i % uniqueCourses.Count];
               service.Enroll(targetCourse.Id, students[i]);
            }
         }

         var uniqueStudentIds = students.Select(s => s.Id).Distinct();
         int sumByStudents = uniqueStudentIds.Sum(id => service.CoursesOf(id));

         service.TotalEnrollments().Should().Be(sumByStudents);
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public Property Service_enroll_and_unenroll_preserves_counts(
            Course course, Student[] initialStudents, Student candidate)
      {
         var repo = new EnrollmentRepository();
         var service = new EnrollmentService(repo);
         service.CreateCourse(course.Id, course.Capacity);

         foreach (var s in initialStudents)
            service.Enroll(course.Id, s);

         var currentCourse = repo.Get(course.Id);
         bool applicable = !currentCourse.IsFull && !currentCourse.IsEnrolled(candidate.Id);
         bool ok = true;

         if (applicable)
         {
            int totalBefore = service.TotalEnrollments();
            int studentCoursesBefore = service.CoursesOf(candidate.Id);

            service.Enroll(course.Id, candidate);
            service.Unenroll(course.Id, candidate.Id);

            ok = service.TotalEnrollments() == totalBefore
                 && service.CoursesOf(candidate.Id) == studentCoursesBefore;
         }

         return ok.When(applicable);
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public void Creating_duplicate_course_throws_InvalidOperationException(Course course)
      {
         var repo = new EnrollmentRepository();
         var service = new EnrollmentService(repo);
         service.CreateCourse(course.Id, course.Capacity);

         Action act = () => service.CreateCourse(course.Id, course.Capacity);

         act.Should().Throw<InvalidOperationException>();
      }
   }
}
