# LadyCare – Women's Healthcare Clinic Management System

## About the Project

**LadyCare** is a web-based healthcare clinic management system designed to simplify the interaction between patients, doctors, and clinic administrators.

The system provides an organized platform where patients can explore medical services, find doctors, book appointments, and manage their bookings. Doctors can manage their appointments, while administrators oversee clinic operations.

## Technologies Used

- **Backend:** C#, ASP.NET Core MVC (.NET 9)
- **Frontend:** HTML, CSS, JavaScript, Bootstrap
- **Database:** Microsoft SQL Server
- **ORM:** Entity Framework Core
- **Authentication & Authorization:** ASP.NET Core Identity
- **Version Control:** Git & GitHub

## Main Features

### 1. Patient Features
- Register and log in.
- Browse available doctors and medical specializations.
- Explore clinic services.
- Book appointments with doctors.
- View appointment details and booking status.
- Cancel appointments.

### 2. Doctor Features
- Secure doctor login.
- Doctor dashboard.
- View patient appointments.
- Manage appointment-related activities.
- Access relevant appointment information.

### 3. Admin Features
- Secure admin dashboard.
- Manage doctors.
- Add and edit doctor information.
- Manage doctor approval and activation status.
- Manage medical specializations.
- Manage clinic services.
- Monitor clinic operations.

### 4. Authentication & Authorization
The system uses ASP.NET Core Identity for user authentication and role-based authorization.

The application supports three main roles:
- **Admin**
- **Doctor**
- **Patient**

Each role has access to specific features and pages according to its permissions.

## Project Architecture

The project follows the Model-View-Controller (MVC) architectural pattern.

- **Models:** Represent application entities and database structures.
- **Views:** Handle the user interface and presentation.
- **Controllers:** Process requests and manage application logic.
- **ViewModels:** Transfer the required data between controllers and views.
- **Data Layer:** Handles database operations using Entity Framework Core.

## Database

The application uses Microsoft SQL Server with Entity Framework Core.

Main database entities include:

- ApplicationUser
- Doctor
- Specialization
- Service
- DoctorService
- Appointment

Entity Framework Core Code First Migrations are used to manage database schema changes.

## Getting Started

### Prerequisites

Make sure you have installed:

- Visual Studio 2022
- .NET 9 SDK
- Microsoft SQL Server
- SQL Server Management Studio (SSMS)

### Installation

1. Clone the repository:

   ```bash
   git clone YOUR_REPOSITORY_URL
   ```

2. Open the solution file in Visual Studio.

3. Configure your SQL Server connection string in `appsettings.json`.

4. Open the Package Manager Console and run:

   ```powershell
   Update-Database
   ```

5. Build and run the application.

## Project Team

Developed as a collaborative software development project using Git and GitHub.

---

**LadyCare – Making Healthcare Management Easier.**
