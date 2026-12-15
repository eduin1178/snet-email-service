using IntegrationTests.Infrastructure;

// Un solo PostgreSQL y una sola Api para todo el proyecto (ver skill `backend-integration-tests`).
[assembly: AssemblyFixture(typeof(ApiFactory))]

// Los tests comparten la base y la limpian con Respawn antes de cada uno: no corren en paralelo
// (parallelizeTestCollections = false en xunit.runner.json).
