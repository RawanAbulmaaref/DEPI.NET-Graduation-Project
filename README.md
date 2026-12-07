# TaskFlow – Project & Task Management System

\<p align="center">   \<strong>A Unified Platform for Project Management, Team Collaboration, and Workflow Tracking\</strong> \</p>

## 📌 About The Project

**TaskFlow** is a web-based project and task management system designed to help teams organize their work, collaborate efficiently, and track project progress in one centralized platform.

The system brings together project organization, task management, team collaboration, workflow visualization, time tracking, and performance monitoring.

TaskFlow aims to simplify project management by providing teams with the tools they need to plan tasks, manage responsibilities, monitor deadlines, and stay updated on project activities.

## ✨ Key Features

### 1. User & Team Management

- Secure authentication and authorization.
- Role-based access control.
- Workspace and team management.
- Member invitations and permissions.
- Support for Owner, Admin, Member, and Viewer roles.

### 2. Project Management

- Create and manage projects.
- Project templates.
- Customizable Kanban boards and columns.
- Swimlanes and Work-in-Progress (WIP) limits.
- Labels, custom fields, and saved filters.

### 3. Task Management

- Create, edit, assign, and manage tasks.
- Set priorities, deadlines, and estimates.
- Support for subtasks and checklists.
- Task dependencies.
- Task templates, archiving, copying, and moving.

### 4. Workflow Visualization

- Interactive Kanban boards.
- Drag-and-drop task management.
- Gantt chart visualization.
- Project milestones and sprint planning.
- Task progress tracking.

### 5. Real-Time Collaboration

- Task comments and discussions.
- Team member mentions.
- File attachments.
- Real-time updates using SignalR.
- Live task-viewing indicators.

### 6. Notifications & Activity Tracking

- In-app notifications.
- Email notifications.
- Deadline and assignment reminders.
- Activity logs and audit trails.
- Notification preferences.

### 7. Time Tracking & Analytics

- Task time tracking and timers.
- Estimated versus actual time comparison.
- Timesheets.
- Project dashboards and visual reports.
- Sprint burndown and velocity charts.

### 8. Advanced Features

- Global search and advanced filtering.
- Automation rules.
- Webhook integrations.
- Dashboard customization.
- Dark mode and responsive interface.
- Keyboard shortcuts.

## 🏗️ System Architecture

TaskFlow follows a **Four-Layer Architecture** to separate responsibilities and improve maintainability, scalability, and code organization.

| Layer                      | Responsibility                                                                   |
| -------------------------- | -------------------------------------------------------------------------------- |
| Presentation Layer (PL)    | Handles the user interface and user interactions.                                |
| Business Logic Layer (BLL) | Contains application logic and business rules.                                   |
| Data Access Layer (DAL)    | Handles database operations using Entity Framework Core and repository patterns. |
| Domain Layer               | Contains the core entities and domain models.                                    |

### Design Patterns & Practices

- **Repository Pattern:** Abstracts data access operations.
- **Unit of Work Pattern:** Coordinates database operations.
- **Dependency Injection:** Reduces coupling between application components.
- **N-Tier Architecture:** Separates application responsibilities into layers.

## 🛠️ Technologies Used

| Technology            | Purpose                           |
| --------------------- | --------------------------------- |
| C#                    | Main programming language         |
| ASP.NET Core MVC      | Web application framework         |
| .NET 10               | Application platform              |
| Entity Framework Core | ORM and database access           |
| SQL Server            | Relational database               |
| ASP.NET Identity      | Authentication and authorization  |
| Bootstrap 5           | Responsive user interface         |
| HTML, CSS, JavaScript | Frontend development              |
| SignalR               | Real-time communication           |
| Dragula.js            | Kanban drag-and-drop              |
| Frappe Gantt          | Gantt chart visualization         |
| Chart.js              | Dashboard charts                  |
| Git & GitHub          | Version control and collaboration |

## 🗄️ Database

TaskFlow uses **SQL Server** as its relational database and **Entity Framework Core** for database operations.

The database is designed to manage relationships between users, workspaces, teams, projects, boards, tasks, and collaboration activities.

Database schema changes are managed through Entity Framework Core migrations.

## ⚙️ Getting Started

Follow these steps to run the project locally.

### Prerequisites

Make sure you have installed:

- .NET 10 SDK
- SQL Server or SQL Server LocalDB
- Visual Studio 2022 or a compatible IDE
- Git

### 1. Clone the Repository

```bash
git clone <YOUR_REPOSITORY_URL>
```

### 2. Navigate to the Project Folder

```bash
cd TaskFlow
```

### 3. Configure the Database Connection

Open the `appsettings.json` file in the Presentation Layer project and configure the connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\MSSQLLocalDB;Database=TaskFlowDb;Trusted_Connection=True;TrustServerCertificate=True"
  }
}
```

Update the connection string according to your local SQL Server configuration.

### 4. Restore Dependencies

```bash
dotnet restore
```

### 5. Apply Database Migrations

Open the Package Manager Console in Visual Studio and use the DAL project as the migrations project and the PL project as the startup project.

```powershell
Update-Database -Project TaskManagementSystem.DAL -StartupProject TaskManagementSystem.PL -Context AppDbContext
```

### 6. Build the Solution

```bash
dotnet build
```

### 7. Run the Application

```bash
dotnet run --project TaskManagementSystem.PL
```

Open the local URL displayed in the terminal or browser launch window.

## 🔐 Security Notes

- Do not commit passwords, private keys, or production connection strings.
- Configure your local database connection before running the application.
- Keep sensitive configuration values outside public source control.

## 🎯 Project Goals

TaskFlow focuses on:

- Centralizing project and task management.
- Improving communication between team members.
- Organizing workflows and responsibilities.
- Monitoring project schedules and progress.
- Supporting better decisions through dashboards and reports.

## 🚀 Future Improvements

Potential future improvements include:

- Further performance optimization.
- Expanded reporting and analytics.
- Additional integrations with external services.
- Enhanced automated testing and deployment workflows.

## 👥 Team

Developed as a collaborative software development project.

## 📄 License

This project was developed for educational and demonstration purposes.

---

\<p align="center">
&#x20; \<strong>TaskFlow – Organize Work. Empower Teams. Track Progress.\</strong>
\</p>
# DEPI-.NET-Graduation-Project
