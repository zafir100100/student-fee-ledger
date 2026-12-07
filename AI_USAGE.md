# AI usage disclosure

ChatGPT was used as an implementation assistant to translate the supplied assignment brief into a project structure, draft application code, and prepare the documentation.

The generated design was checked against the brief's explicit requirements, especially immutable admission fee snapshots, integer-BDT discount rounding, transactional due checks, branch-local receipt numbering, reversal history, and Bangladesh-time daily reporting. AI-generated code still requires normal engineering review and execution in the target environment.

The authoring environment used for this delivery did not provide the .NET SDK or Docker Engine. Consequently, a local `dotnet build`, `dotnet test`, or `docker compose up` could not be executed here. The project includes Docker build definitions and unit tests, but the recipient should run the documented commands in an environment with Docker/.NET installed before submission.
