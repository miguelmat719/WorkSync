##
# WorkSync
WorkSync is an offline-capable work order app for field service teams. Technicians create and update work orders without a connection. The app stores changes locally in SQLite and syncs them with a central server when a connection returns.
##

## Features
- Create, edit, and delete work orders (title, description, assignee, and status: Open, In Progress, Completed) while offline
- Local storage in SQLite, so work orders persist across app restarts
- Change tracking with a pending changes counter for edits that have not synced yet
- Push sync of local changes and pull sync of changes made on other devices
- Deletes sync as tombstones (`IsDeleted`) instead of disappearing silently
- Last-write-wins conflict handling based on `LastModifiedUtc`, with rejected pushes logged
- Audit trail of every create, update, and delete, synced to the server
- Automatic sync on app start and whenever the network connection changes, plus a manual Sync Now button
- Sync is skipped while offline and retried later, so no changes are lost
##

## Team
- Miguel Valle
- Dylan Lopez
- Matthew Smith
##

## Architecture
WorkSync has three projects: a .NET MAUI mobile app, an ASP.NET Core API, and a shared contracts library that both use for the data sent over the network.

```mermaid
flowchart LR
    subgraph Device["Mobile device (WorkSync.App)"]
        UI["MainPage / WorkOrderFormPage"] --> VM["MainViewModel"]
        VM --> DB[("SQLite<br/>worksync.db3")]
        VM --> Sync["SyncService"]
        Sync --> DB
    end
    Sync <-->|"HTTPS (JSON DTOs from WorkSync.Contracts)"| Tunnel["Microsoft Dev Tunnel"]
    Tunnel <--> API["WorkSync.Api<br/>ASP.NET Core minimal API"]
    API --> SDB[("SQLite via EF Core<br/>worksync-server.db")]
```

- **WorkSync.App**: MVVM app. Every change is saved to the local SQLite database first and marked as pending (`IsDirty`). `SyncService` sends pending changes to the server and pulls changes from other devices.
- **WorkSync.Api**: Minimal API that stores the shared copy of every work order and audit entry in SQLite through EF Core. It decides conflicts and stamps each accepted change with `ServerUpdatedUtc` so devices can ask for "everything since my last pull".
- **WorkSync.Contracts**: Shared DTOs (`WorkOrderDto`, `AuditEntryDto`, `PushResult`, `PullResult`), so the app and API always agree on the data format.
- **Dev Tunnel**: Exposes the locally running API over a public HTTPS URL so physical devices and emulators on other machines can reach it.
##

## Project Structure
```
WorkSync/
├── WorkSync.slnx                 Solution file
├── global.json                   Pins the .NET SDK version
├── docs/screenshots/             Progress report screenshots
└── src/
    ├── WorkSync.App/             .NET MAUI client
    │   ├── Models/               WorkOrder and AuditEntry (SQLite tables)
    │   ├── ViewModels/           MainViewModel (CRUD, sync commands, auto sync)
    │   ├── Services/             WorkOrderDatabase, SyncService, AppSettings
    │   ├── Resources/            Styles, colors, images, and fonts
    │   ├── MainPage.xaml         Work order list, pending changes, and Sync Now
    │   └── WorkOrderFormPage.xaml  Create and edit form
    ├── WorkSync.Api/             ASP.NET Core minimal API
    │   ├── Program.cs            Endpoints
    │   ├── Data/                 EF Core DbContext and entities
    │   └── Migrations/           EF Core migrations
    └── WorkSync.Contracts/       Shared DTOs
```
##

## Tech Stack
- Mobile: .NET MAUI, MVVM with CommunityToolkit.Mvvm, SQLite (sqlite-net-pcl)
- Server: ASP.NET Core minimal API, EF Core, SQLite
- Shared: WorkSync.Contracts class library
- Networking: Microsoft Dev Tunnels
##

## Prerequisites
- .NET SDK 11 (preview). The exact version is pinned in `global.json`.
- The .NET MAUI workload: `dotnet workload install maui`
- For Android: the Android SDK and an emulator or a physical device
- The Microsoft Dev Tunnels CLI (`devtunnel`), signed in with `devtunnel user login`
##

## Configuration
The app reads the API address from `ApiBaseUrl` in `src/WorkSync.App/Services/AppSettings.cs`. It points at the team's Dev Tunnel. If you host your own tunnel, replace it with your tunnel's URL for port 5050.

The API stores its data in `worksync-server.db`, created in the folder you run the API from. The app stores its data in `worksync.db3` in the device's app data folder.
##

## Running the Project
The app can currently run on Android, Windows, or Mac Catalyst.

To run the main project, run the following in your terminal:

```
dotnet run --project src/WorkSync.App
```

The app project builds for several platforms, so you may need to choose one with `-f`, for example:

```
dotnet run --project src/WorkSync.App -f net11.0-android
```

```
dotnet run --project src/WorkSync.App -f net11.0-windows10.0.19041.0
```

To open an android emulator to view the app, run the following in your terminal:
```
maui android emulator start
```

To run the API, run the following in your terminal:

```
cd src/WorkSync.Api
```

then run:

```
dotnet run --urls http://localhost:5050
```

To get the tunnel running, run the following in a terminal: 

```
devtunnel host worksync-miguel
```
##

## WorkOrder Domain Entity
| Field | Purpose |
|---|---|
| Id | Guid created on the device, avoids ID collisions offline |
| Title, Description, Status, AssignedTo | Work order data |
| LastModifiedUtc | Change tracking and conflict handling |
| ModifiedBy | Device or user ID for push sync and audit |
| IsDeleted | Tombstone flag for syncing deletes |

The app also keeps two local-only flags: `IsNew` (never synced) and `IsDirty` (has changes waiting to push).
##

## AuditEntry
Every create, update, and delete writes an audit entry on the device. Entries are pushed to the server during sync.

| Field | Purpose |
|---|---|
| WorkOrderId | The work order that changed |
| Action | Create, Update, Delete, or Conflict (a push the server rejected) |
| ChangedBy | Device ID that made the change |
| TimestampUtc | When the change happened |
| Source | Local (made on this device) or Pull (received during sync) |
| ChangesJson | Changed fields with their before and after values |
##

## API Endpoints
| Method | Route | Description |
|---|---|---|
| GET | `/` | Health check. Returns "WorkSync API running" |
| POST | `/pushChanges` | Accepts a list of `WorkOrderDto`. Returns a `PushResult` listing applied and rejected IDs and the server time |
| GET | `/changes?since={timestamp}` | Returns a `PullResult` with every work order changed on the server after `since` (or all of them if `since` is left out) |
| POST | `/pushAudit` | Accepts a list of `AuditEntryDto`. Duplicate entries are ignored. Returns the number saved |

`src/WorkSync.Api/WorkSync.Api.http` can be used to send test requests from Visual Studio or VS Code.
##

## Sync and Conflict Strategy
A sync runs in this order: push pending work orders, push new audit entries, then pull changes from the server. It runs automatically when the app starts and when the network connection changes, and manually with the Sync Now button. If the device is offline, the sync is skipped and the pending changes stay queued.

Conflicts are resolved with **last write wins**, based on when the change was captured on the device (`LastModifiedUtc`):
- If the server's copy is newer than the pushed change, the server rejects it. The app logs the rejection in the audit trail, and the newer server copy replaces the local one on the next pull.
- Otherwise the server accepts the change and stamps it with `ServerUpdatedUtc`, so other devices receive it on their next pull.
- When pulling, the app applies the same rule: a pending local edit that is newer than the incoming copy is kept and pushed on the next sync.
##

## Week 1 Progress Report - Planning and Setup
Chose WorkOrder as the domain entity |
Created the solution with Contracts, Api, and App projects |
Set up local SQLite in the MAUI app; work orders persist across restarts |
Set up the API with EF Core and SQLite |
Stubbed POST /pushChanges and GET /changes?since=timestamp |
Hosted the API through a persistent Dev Tunnel |
##

## Week 2 Progress Report - Local CRUD + changed tracking
Team:
- Dylan: helped with implementing crud operations, updating README
- Miguel: worked on implementing crud operations
- Matthew: worked on implementing change tracking mechanism

Specified progress made:
- made update, clear and delete functions and modified files such as WorkOrderDatabase.cs, MainViewModel.cs, and MainPage.xaml
- tested by updating a previous work order we had in the app, made a new work order, and deleted a previous work order.
- Checked the list to make sure work orders that were updated, changed, and ones that were deleted, went away. 
- In addition, exited out of the app, and re-ran the project to make sure that the updates were saved. 

Screenshots:
Device-ui-beforechange:![UI before](<docs/screenshots/Screenshot 2026-10-21 160758.png>)
Device-ui-afterchange: ![UI after](<docs/screenshots/Screenshot 2026-10-21 161522.png>)
Updated-device-tables-beforechange: ![DeviceTable before](<docs/screenshots/Screenshot 2026-10-21 161904.png>)
Updated-device-tables-afterchange/Device-change-tracking-evidence: ![DeviceTable after](<docs/screenshots/Screenshot 2026-10-21 161909.png>)
##

## Week 3 Progress Report - implement push endpoint + sending pending changes and clearing on success
Team:
Dylan: updated README and helped with testing the changes
Miguel: modified files to make sure the pending changes worked, also modified README
Matthew: implemented push endpoint

Specified progress made:
- implemented push endpoint
- tested the pending changes and it changing successfully on the app as well
- re-opened the app to make sure it saved

Screenshots:
- Database table before changes pushed
<img width="1290" height="1032" alt="Screenshot 2026-10-28 201818" src="https://github.com/user-attachments/assets/25fa70c2-029e-44f5-b198-41de59f21b67" />

- Pending changes waiting to sync
<img width="390" height="895" alt="image" src="https://github.com/user-attachments/assets/1302610c-2c55-4391-8935-358c04b3b821" />

- Pending changes successful push
<img width="390" height="895" alt="Screenshot 2026-10-28 201918" src="https://github.com/user-attachments/assets/043da69e-2e43-41f2-86b2-887d6f373b37" />

- Database after receiving changes
<img width="1290" height="1032" alt="image" src="https://github.com/user-attachments/assets/0a979d77-babd-4275-be57-70636cf4bd83" />

- Database after processing an update
<img width="1290" height="1032" alt="Screenshot 2026-10-28 202032" src="https://github.com/user-attachments/assets/25630773-0285-49d4-9560-f19e719a3ac4" />

## Week 4 Progress Report - implement pull endpoint, apply incoming changes and handling deletes
Team:
Matthew: implemented pull endpoint
Dylan: Updated README and added incoming changes on my mac to test sync now button
Miguel: updated code to some files to be able to test the handle deletes and helped with testing as well.

Screenshots:
- Server database before pull
<img width="1920" height="1032" alt="Screenshot 2026-11-04 113424" src="https://github.com/user-attachments/assets/2c2fc93d-472e-41d9-a607-4956fb289746" />

- Android before pull
<img width="389" height="892" alt="Screenshot 2026-11-04 111100" src="https://github.com/user-attachments/assets/b24695f3-f3ae-4fdf-b144-605116eefd65" />

- Android after pull
<img width="389" height="892" alt="Screenshot 2026-11-04 113526" src="https://github.com/user-attachments/assets/da088851-9ca1-4c5b-b878-52c189932f67" />

- Android from different device
<img width="1025" height="763" alt="Screenshot_2026-11-04_at_11 26 06_AM" src="https://github.com/user-attachments/assets/cda27acb-cf6b-48af-865b-0a0662bd3691" />

- Server database after download
<img width="1920" height="1032" alt="Screenshot 2026-11-04 113510" src="https://github.com/user-attachments/assets/3be30fac-3036-4275-81e5-88620d0e6087" />

## Week 5 Progress Report - implement chosen conflict strategy, add audit logging and add sync button and automatic sync
Team:
Matthew: added audit logging
Dylan: updated README and tested the automatic syncing on my device for offline vs online to make sure it worked, and helped implement the chosen conflict strategy which is last captured on device is accepted.
Miguel: modified files to implement conflict strategy and helped with testing as well.

Screenshots:
- Evidence of conflict strategy working
<img width="375" height="861" alt="Screenshot 2026-11-11 164922" src="https://github.com/user-attachments/assets/6a72e051-090c-43f4-8f23-81d769c39a6e" />
<img width="1026" height="772" alt="Screenshot_2026-11-11_at_4 50 04_PM" src="https://github.com/user-attachments/assets/5997dcb5-1751-46e1-a02f-724e84edabe9" />
  :the two devices hold different edits of the same order.
<img width="1920" height="1032" alt="Screenshot 2026-11-11 165137" src="https://github.com/user-attachments/assets/48582151-a93b-416f-a484-7354be7e9fba" />
  :older edit gets rejected and replaced.
<img width="1920" height="1032" alt="Screenshot 2026-11-11 165230" src="https://github.com/user-attachments/assets/6c703133-2904-4df1-84bd-a8df42571db5" />
  :the server kept the newer edit.

- Evidence of audit logging on device
<img width="1920" height="1032" alt="Screenshot 2026-11-11 162715" src="https://github.com/user-attachments/assets/9d2db13b-099a-459f-aba4-fc010e425809" />

- Evidence of audit logging synced to server
<img width="1920" height="1032" alt="Screenshot 2026-11-11 163045" src="https://github.com/user-attachments/assets/01bc3ae4-ecac-415b-9d42-42247206a390" />

- Evidence of automatic sync attempt both (online and offline)
<img width="375" height="861" alt="Screenshot 2026-11-11 164133" src="https://github.com/user-attachments/assets/e135efbf-6290-473a-bb82-bf9a65053531" />
<img width="375" height="861" alt="Screenshot 2026-11-11 164159" src="https://github.com/user-attachments/assets/70490ec3-3379-4ca7-b464-34de95bb99c0" />

## Week 6 Progress Report - restyle the UI and add a separate page for creating work orders
Team:
Matthew: helped with restyling the UI
Dylan: helped with restyling the UI
Miguel: helped with restyling the UI

Specified progress made:
- restyled the app with the WorkSync logo, an orange header bar, and new colors and styles in Colors.xaml and Styles.xaml
- moved creating and editing work orders to a separate page (WorkOrderFormPage) with Back and Clear buttons
- redesigned the work order list as cards that show the order number, status, title, description, and assignee
- moved Sync Now into the header and added a pending changes banner that shows when changes are waiting to sync
- tested by adding new work orders, selecting one, and editing it to make sure everything still worked after the restyle

Screenshots:
- Home screen with no work orders
<img width="390" height="867" alt="week6-main-empty" src="docs/screenshots/week6-main-empty.png" />

- New work order page
<img width="390" height="867" alt="week6-new-work-order" src="docs/screenshots/week6-new-work-order.png" />

- Work order list with pending changes waiting to sync
<img width="390" height="867" alt="week6-work-order-list" src="docs/screenshots/week6-work-order-list.png" />

- Selected work order ready to edit or delete
<img width="390" height="867" alt="week6-selected-order" src="docs/screenshots/week6-selected-order.png" />

- Edit work order page
<img width="390" height="867" alt="week6-edit-work-order" src="docs/screenshots/week6-edit-work-order.png" />
