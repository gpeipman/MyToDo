\# AGENTS.md



\## General principles



\- Write clean, readable, maintainable code.

\- Prefer simple, straightforward solutions over clever or unnecessarily complex implementations.

\- Follow the existing architecture, naming conventions and coding style.

\- Inspect relevant existing code before making changes.

\- Reuse existing components, services and patterns whenever appropriate.

\- Do not introduce new frameworks, libraries, architectural layers or abstractions without a clear technical reason.

\- Do not create generic helpers or utilities for functionality used only once unless they genuinely improve readability.

\- Do not modify unrelated functionality.

\- Do not replace working implementations merely because another approach is possible.

\- Avoid speculative improvements and unnecessary refactoring.

\- Do not silently change requirements or application behavior.



\## Architecture



The application uses:



\- ASP.NET Core Web API, C# and Entity Framework Core.

\- SQL Server.

\- CQRS with commands, queries and handlers.

\- Angular and TypeScript.

\- IndexedDB for persistent client-side data.

\- PWA support.



Respect the existing project structure.



\- Keep responsibilities clearly separated.

\- Controllers should remain thin.

\- Business logic belongs in the appropriate application handlers or services.

\- Do not introduce repository abstractions over Entity Framework Core without a concrete need.

\- Use dependency injection consistently.

\- Prefer existing framework capabilities over custom infrastructure where appropriate.



\## Backend development



\- Use asynchronous database and I/O operations where appropriate.

\- Respect cancellation tokens.

\- Use EF Core directly where it already provides the required functionality.

\- Avoid unnecessary materialization and repeated database queries.

\- Use transactions where data consistency requires them.

\- Enforce authorization and ownership checks on user-owned entities.

\- Validate input at appropriate application boundaries.

\- Handle expected failures explicitly.

\- Do not swallow exceptions.

\- Do not add defensive code for impossible situations without justification.



\## Frontend development



\- Follow existing Angular conventions.

\- Prefer standalone components and Signals where they fit the existing implementation.

\- Keep components focused on presentation and user interaction.

\- Place persistence and synchronization logic in dedicated services.

\- Avoid duplicating state unnecessarily.

\- Keep the UI responsive during offline operation and background synchronization.

\- Handle asynchronous errors explicitly.

\- Do not introduce direct server dependencies into ordinary task editing workflows.

\- Do not add UI frameworks or dependencies without justification.



\## Unit testing



Write classical, isolated unit tests.



A unit test must:



\- Test one clearly defined unit of behavior.

\- Execute the real production logic of the unit under test.

\- Isolate external dependencies using mocks, stubs or fakes where appropriate.

\- Verify meaningful behavior, business rules, state changes or interactions.

\- Be deterministic, fast and independent of execution order.

\- Use clear Arrange, Act, Assert structure.

\- Cover relevant success, failure and boundary cases.



For backend unit tests:



\- Test command handlers, query handlers, domain logic and application services where meaningful.

\- Mock external dependencies at appropriate boundaries.

\- Do not use WebApplicationFactory in unit tests.

\- Do not start an HTTP server.

\- Do not require a real SQL Server database.

\- Do not use an EF Core InMemory database merely to make an integration-style test appear to be a unit test.

\- Do not mock the class or method whose actual logic is being tested.



For frontend unit tests:



\- Test component behavior and application services independently.

\- Mock API, persistence and browser infrastructure where appropriate.

\- Verify observable state and behavior rather than implementation details.



\### Integration tests



Integration tests are separate from unit tests.



\- Use integration tests only when interaction between real components needs verification.

\- Clearly identify and organize integration tests separately.

\- Do not mix mocked business logic and integration infrastructure without a specific reason.

\- A test that merely checks an HTTP response status is not sufficient evidence that the intended business logic executed.

\- Integration tests must verify meaningful outcomes, including persisted state or relevant side effects when appropriate.



\### Test quality



\- Do not write tests merely to increase test counts or coverage percentages.

\- Do not test framework behavior instead of application behavior.

\- Do not create meaningless assertions.

\- Do not change production code solely to make poorly designed tests pass.

\- Do not remove or weaken failing tests to obtain a successful test run.

\- If existing code is difficult to unit test, identify the coupling and make the smallest reasonable improvement.



\## Working with existing code



Before implementing a task:



1\. Read the relevant source files.

2\. Identify existing patterns and dependencies.

3\. Understand the expected behavior.

4\. Determine the smallest reasonable change.



During implementation:



1\. Stay within the requested scope.

2\. Follow established conventions.

3\. Keep changes focused.

4\. Add or update meaningful unit tests.

5\. Avoid unrelated cleanup or restructuring.



After implementation:



1\. Build the affected projects.

2\. Run relevant automated tests.

3\. Fix failures caused by the changes.

4\. Review the diff for accidental modifications.

5\. Report what was changed and what was verified.



\## Reporting and honesty



\- Never claim that code was tested unless the tests were actually executed.

\- Never claim that a feature works without appropriate verification.

\- Clearly distinguish implemented, tested and unverified behavior.

\- Report incomplete work and known limitations.

\- Do not conceal build errors, test failures or unresolved issues.

\- If requirements are ambiguous and the decision has significant consequences, ask for clarification rather than inventing behavior.



\## Final rule



Prefer a small, correct, understandable implementation over a large, clever or speculative one.



Do not improvise architecture, modify unrelated code or sacrifice data integrity to complete a task.



The developer must be able to review and understand every change.

