package pl.ambit.calculations.infrastructure

import jakarta.enterprise.context.RequestScoped
import jakarta.enterprise.inject.Produces
import jakarta.inject.Singleton
import java.time.Clock
import java.time.Instant
import java.time.LocalDateTime
import java.time.ZoneOffset
import java.time.temporal.ChronoUnit

/**
 * Kto działa - trafia do kolumn calculated_by / closed_by / recorded_by / acted_by.
 * Na razie bez logowania stała nazwa; po dodaniu OIDC/JWT czytaj login z tokenu.
 */
@RequestScoped
class CurrentPerson {
    val login: String = "app"
}

/** Zegar wstrzykiwany zamiast Instant.now(): test może podać Clock.fixed. */
class ClockProducer {
    @Produces
    @Singleton
    fun clock(): Clock = Clock.systemUTC()
}

/** Kolumny datetime2(0) trzymają czas UTC (domyślnie sysutcdatetime()). */
internal fun Instant.toUtcColumn(): LocalDateTime = LocalDateTime.ofInstant(truncatedTo(ChronoUnit.SECONDS), ZoneOffset.UTC)

internal fun LocalDateTime.fromUtcColumn(): Instant = toInstant(ZoneOffset.UTC)
