# AI usage disclosure

ChatGPT was used as an implementation assistant to translate the supplied assignment brief into a project structure, draft application code, and prepare the documentation.

The generated design was checked against the brief's explicit requirements, especially immutable admission fee snapshots, integer-BDT discount rounding, transactional due checks, branch-local receipt numbering, reversal history, and Bangladesh-time daily reporting. AI-generated code still requires normal engineering review and execution in the target environment.

The authoring environment used for this delivery did not provide the .NET SDK or Docker Engine. Consequently, a local `dotnet build`, `dotnet test`, or `docker compose up` could not be executed here. The project includes Docker build definitions and unit tests, but the recipient should run the documented commands in an environment with Docker/.NET installed before submission.

During review, two generated implementation issues were caught and corrected: (1) checking a decimal percentage with direct JavaScript floating-point equality can reject valid two-decimal values, so the UI now validates the decimal text and performs the percentage calculation with integer basis points; (2) the UI preview and backend could allocate tied course-discount remainders in different orders, so both now use course-ID order. These were caught by comparing the frontend calculations and ordering with the backend rules. No runtime build defect can be ruled out because .NET and Docker execution was unavailable in the authoring environment.

Validation performed in this authoring environment: frontend JavaScript/JSX files were syntax-parsed, the frontend fee-preview rounding/allocation cases were executed, the Compose YAML and .NET project XML were parsed, and the runtime configuration shell script passed `sh -n`. These checks do not replace a real .NET build, Docker image build, database concurrency test, or browser test.
