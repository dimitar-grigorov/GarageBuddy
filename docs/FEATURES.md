# What GarageBuddy can do

Everything here works today. The main paths on the server have a test behind them, not everything. The windows over the lists, the map and the themes are checked by hand.
A new feature adds its line in the same change.

- **Vehicles**
  - customer, brand, model, registration number, VIN, date of manufacture, fuel, gearbox, drivetrain, engine capacity and power, notes
  - only the customer and the brand are required, the rest can come later
  - choosing a brand offers only its models
- **Customers**
  - name, company, phone, e-mail, address, picture from a link, notes
  - an account for the customer, if wanted; it sees nothing of the pages of the garage
- **Catalogue**
  - 129 brands with 4166 models, ready to load during the setup; the list is American, so some European brands have to be added
  - brands, models, fuel, gearbox and drivetrain types can be added and changed
  - a model that is in use cannot move to another brand
- **The garage**
  - a public page with its name, address, phone, working hours and place, chosen on a map
  - e-mail, description and picture from a link, which are kept but shown nowhere else
- **Every list and record**
  - searching without regard for capital letters, and pages; most lists can be sorted
  - small forms open in a window over the list, and the list stays where it was
  - nothing is deleted: a record is deactivated, stays in the history and is no longer offered for choice
  - when two people change the same record, the second one is told and nothing is overwritten
  - who created and changed it, and when; it is kept in the database and only partly shown
- **People and rights**
  - administrator, manager and mechanic; the mechanic does not see the settings and the users
  - an account can be deactivated: it closes everywhere with the next click
  - the last administrator cannot be removed by mistake
- **Login and passwords**
  - a forgotten password with a link by mail, or with a command on the server when there is no mail
  - changing your own password, which closes the other devices
  - easy passwords are refused; one place has ten tries a minute, and fifty wrong ones lock the account for ten minutes
- **Mail**
  - through any mail server: your own or a service such as SendGrid, Brevo or Gmail
  - only over an encrypted connection, unless a setting allows another one
- **Installation**
  - one command with Docker, for ordinary and ARM processors, or as a program on Windows and Linux
  - PostgreSQL or SQL Server
  - setup in the browser with a code from the log, or without a browser through the settings
  - with Docker the database, its user and its password are made by themselves
  - behind a reverse proxy with https
  - a new version updates the database on start, or with a command
- **Backup** (PostgreSQL, by itself with Docker)
  - every day, kept for a month, and the first of each month for a year; one more by hand at any time
  - each one is tried out by restoring it
  - a warning on the pages when there has been none for two days
  - restoring with one command while the site works, also on a new machine; the garage from before it is kept
  - one more before a new version changes the database, and no change without it
- **Pages**
  - on a computer and on a phone, light and dark
  - in English

What comes next is the work on each car: repairs, parts and its history. Wishes are welcome in the [issues](https://github.com/dimitar-grigorov/GarageBuddy/issues).
