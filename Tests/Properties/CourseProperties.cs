using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
   public class CourseProperties
   {
      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public void Course_invariants_hold_after_any_enrollments(Course course, Student[] students)
      {
         foreach (var student in students)
         {
            course.Enroll(student);

            course.Students.Count.Should().BeInRange(0, course.Capacity);
            course.Students.Select(s => s.Id).Should().OnlyHaveUniqueItems();
            course.FreeSeats.Should().BeGreaterThanOrEqualTo(0);
            course.IsFull.Should().Be(course.FreeSeats == 0);
         }
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public Property Enroll_new_student_succeeds_when_space_available(Course course, Student[] initialStudents, Student candidate)
      {
         foreach (var s in initialStudents)
         {
            course.Enroll(s);
         }

         bool applicable = !course.IsFull && !course.IsEnrolled(candidate.Id);
         bool ok = true;

         if (applicable)
         {
            int seatsBefore = course.FreeSeats;
            bool enrolled = course.Enroll(candidate);

            ok = enrolled
                 && course.IsEnrolled(candidate.Id)
                 && course.FreeSeats == seatsBefore - 1;
         }

         return ok.When(applicable);
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public Property Enrolling_same_student_twice_is_idempotent(Course course, Student[] initialStudents, Student target)
      {
         foreach(var s in initialStudents)
         {
            course.Enroll(s);
         }

         course.Enroll(target);
         bool applicable = course.IsEnrolled(target.Id);
         bool ok = true;

         if (applicable)
         {
            int countBefore = course.Students.Count;
            int freeBefore = course.FreeSeats;

            var duplicateInstance = new Student(target.Id);
            bool secondAttempt = course.Enroll(duplicateInstance);

            ok = !secondAttempt
                 && course.Students.Count == countBefore
                 && course.FreeSeats == freeBefore;
         }

         return ok.When(applicable);
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public Property Enroll_then_unenroll_restores_initial_state(
            Course course, Student[] initialStudents, Student candidate)
      {
         foreach (var s in initialStudents)
         {
            course.Enroll(s);
         }

         bool applicable = !course.IsFull && !course.IsEnrolled(candidate.Id);
         bool ok = true;

         if (applicable)
         {
            var idsBefore = course.Students.Select(s => s.Id).ToList();
            int freeBefore = course.FreeSeats;

            course.Enroll(candidate);
            course.Unenroll(candidate.Id);

            ok = course.FreeSeats == freeBefore
                 && !course.IsEnrolled(candidate.Id)
                 && course.Students.Select(s => s.Id).SequenceEqual(idsBefore);
         }

         return ok.When(applicable);
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public void Enroll_null_student_throws_ArgumentNullException(Course course)
      {
         Action act = () => course.Enroll(null!);

         act.Should().Throw<ArgumentNullException>();
      }

      [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
      public Property Unenroll_not_enrolled_student_throws_InvalidOperationException(
            Course course, Student[] initialStudents, Student stranger)
      {
         foreach (var s in initialStudents)
         {
            course.Enroll(s);
         }

         bool applicable = !course.IsEnrolled(stranger.Id);
         bool ok = true;

         if (applicable)
         {
            Action act = () => course.Unenroll(stranger.Id);
            act.Should().Throw<InvalidOperationException>();
         }

         return ok.When(applicable);
      }
   }
}
