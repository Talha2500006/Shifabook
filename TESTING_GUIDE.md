# ShifaBook User Testing Guide (5 Testers)

## Tester Task List
Give each tester the deployed PWA URL and one of the demo accounts (`ShifaBook123!`):

### Patients (3 testers — use `patient1@shifabook.test` or register a new account)
1. **Register / Login**: Sign in or create a new patient account.
2. **AI Symptom Guide**: Open *AI Symptom Guide*, type `"I have a skin rash and itching"`, and click **Find Dermatology Doctors**.
3. **Book Appointment**: Pick a doctor, select tomorrow's first available slot, enter a reason, and confirm.
4. **Live Slot Check**: Open a second browser tab on the same doctor's slot picker and verify the booked slot disappeared.
5. **Cancel & Notifications**: Open *My Appointments*, verify your booking, check *Notifications*, then cancel the appointment and verify the slot becomes available again.

### Doctor (1 tester — `doctor1@shifabook.test`)
1. Open *My Schedule*, pick the date of a booked appointment.
2. Click **Confirm**, then **Complete**, and verify the status badge updates.

### Admin (1 tester — `admin@shifabook.test`)
1. Open *Admin Dashboard*.
2. Check the 5 summary cards and the 7-day SVG bookings chart.
3. Filter the table by date, doctor, and status.
4. Have a patient book a slot in another tab and observe the dashboard updating live.

---

## Feedback Form Outline (Google Form)
1. **Role tested**: Patient / Doctor / Admin
2. **Ease of use (1–5)**: How easy was it to complete your tasks?
3. **Speed & responsiveness (1–5)**: Did live updates and page loads feel fast?
4. **Clarity (1–5)**: Were labels, status badges, and error messages clear?
5. **Open question 1**: What was confusing or took extra clicks?
6. **Open question 2**: What is missing or broke during your test?
