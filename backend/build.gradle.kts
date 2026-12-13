plugins {
    kotlin("jvm") version "2.4.20"
    kotlin("plugin.allopen") version "2.4.20"
    // Konstruktor bezargumentowy dla @Entity, @Embeddable i @MappedSuperclass (Hibernate tworzy encje przez refleksję).
    kotlin("plugin.jpa") version "2.4.20"
    id("io.quarkus")
}

repositories {
    mavenCentral()
    mavenLocal()
}

// Wersja platformy z gradle.properties (delegat `by project` jest przestarzały od Gradle 9.6).
val quarkusPlatformGroupId = project.property("quarkusPlatformGroupId") as String
val quarkusPlatformArtifactId = project.property("quarkusPlatformArtifactId") as String
val quarkusPlatformVersion = project.property("quarkusPlatformVersion") as String

dependencies {
    implementation(enforcedPlatform("${quarkusPlatformGroupId}:${quarkusPlatformArtifactId}:${quarkusPlatformVersion}"))
    implementation("io.quarkus:quarkus-rest-jackson")
    implementation("io.quarkus:quarkus-smallrye-health")
    implementation("io.quarkus:quarkus-hibernate-orm")
    implementation("io.quarkus:quarkus-hibernate-validator")
    implementation("io.quarkus:quarkus-flyway")
    // Flyway rozpoznaje SQL Server dopiero z tym modułem (wersja z BOM Quarkusa).
    implementation("org.flywaydb:flyway-sqlserver")
    implementation("io.quarkus:quarkus-jdbc-mssql")
    implementation("io.quarkus:quarkus-smallrye-openapi")
    implementation("io.quarkus:quarkus-kotlin")
    // Jackson 3 (Quarkus 4): data class bez konstruktora bezargumentowego, wartości domyślne parametrów.
    implementation("tools.jackson.module:jackson-module-kotlin")
    implementation("io.quarkus:quarkus-arc")
    testImplementation("io.quarkus:quarkus-junit")
    testImplementation("io.rest-assured:rest-assured")
}

group = "pl.ambit.calculations"
version = "1.0.0-SNAPSHOT"

// Klasy Kotlina są domyślnie final, a CDI i Hibernate potrzebują proxy.
allOpen {
    annotation("jakarta.ws.rs.Path")
    annotation("jakarta.enterprise.context.ApplicationScoped")
    annotation("jakarta.enterprise.context.RequestScoped")
    annotation("jakarta.persistence.Entity")
    annotation("jakarta.persistence.Embeddable")
    annotation("jakarta.persistence.MappedSuperclass")
    annotation("io.quarkus.test.junit.QuarkusTest")
}

kotlin {
    // Kompilacja, testy i uruchomienie zawsze na JDK 25, niezależnie od JVM, którym wywołano Gradle
    // (IntelliJ: Gradle JVM / Project SDK). Ustawia też jvmTarget Kotlina i release Javy na 25.
    jvmToolchain(25)
    compilerOptions {
        javaParameters = true
    }
}

// Dev Services dla SQL Servera (Quarkus 4.0.2) ustawiają kontenerowi cpuset 0..(availableProcessors-1) JVM testów.
// Gdy Docker (Docker Desktop / WSL) ma mniej procesorów niż Windows, Docker odrzuca kontener
// ("Requested CPUs are not available"). JVM testów widzi więc tyle procesorów, ile ma Docker.
// Nadpisanie: -PtestCpus=<n>; bez Dockera albo przy błędzie `docker info` nic nie zmieniamy.
val dockerCpus: Provider<String> = providers.gradleProperty("testCpus").orElse(
    providers.exec {
        commandLine("docker", "info", "--format", "{{.NCPU}}")
        isIgnoreExitValue = true
    }.standardOutput.asText.map { it.trim() },
)

tasks.test {
    val cpus = runCatching { dockerCpus.get().toInt() }.getOrNull()
    if (cpus != null && cpus in 1 until Runtime.getRuntime().availableProcessors()) {
        jvmArgs("-XX:ActiveProcessorCount=$cpus")
    }
}
