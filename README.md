WorkSync
WorkSync is an offline-capable work order app for field service teams. Technicians create and update work orders without a connection. The app stores changes locally in SQLite and syncs them with a central server when a connection returns.

Team
Miguel Valle: API, database, Dev Tunnel |
Dylan Lopez: README, MAUI project |
Matthew Smith: Helped with README

Tech Stack
Mobile: .NET MAUI, MVVM with CommunityToolkit.Mvvm, SQLite (sqlite-net-pcl)
Server: ASP.NET Core minimal API, EF Core, SQLite
Shared: WorkSync.Contracts class library
Networking: Microsoft Dev Tunnels

Domain Entity: WorkOrder
| Field | Purpose |
|---|---|
| Id | Guid created on the device, avoids ID collisions offline |
| Title, Description, Status, AssignedTo | Work order data |
| LastModifiedUtc | Change tracking and conflict handling |
| ModifiedBy | Device or user ID for push sync and audit |
| IsDeleted | Tombstone flag for syncing deletes |

Week 1 Progress: Planning and Setup
Chose WorkOrder as the domain entity |
Created the solution with Contracts, Api, and App projects |
Set up local SQLite in the MAUI app; work orders persist across restarts |
Set up the API with EF Core and SQLite |
Stubbed POST /pushChanges and GET /changes?since=timestamp |
Hosted the API through a persistent Dev Tunnel |

Running the Project
API: cd src/WorkSync.Api then dotnet run --urls http://localhost:5050
Tunnel: devtunnel host worksync-miguel
App: run WorkSync.App on Android, Windows, or Mac Catalyst

Week 2 Progress: Local CRUD + changed tracking

Team:
Dylan: helped with implementing crud operations, updating README
Miguel: worked on implementing crud operations
Matthew: worked on implementing change tracking mechanism

made update, clear and delete functions and modified files such as WorkOrderDatabase.cs, MainViewModel.cs, and MainPage.xaml
tested by updating a previous work order we had in the app, made a new work order, and deleted a previous work order.
Checked the list to make sure work orders that were updated, changed, and ones that were deleted, went away. 
In addition, exited out of the app, and re-ran the project to make sure that the updates were saved. 
