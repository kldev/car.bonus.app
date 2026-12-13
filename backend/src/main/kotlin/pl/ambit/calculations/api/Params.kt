package pl.ambit.calculations.api

import java.time.LocalDate
import java.time.YearMonth
import java.time.format.DateTimeParseException
import pl.ambit.calculations.domain.InvalidDataException
import pl.ambit.calculations.domain.Problem

/** Miesiąc w ścieżce: "2026-11" albo dowolny dzień miesiąca "2026-11-15" (jak @month w procedurze). */
internal fun parseMonth(text: String): YearMonth =
    runCatching { YearMonth.parse(text) }.getOrNull()
        ?: runCatching { YearMonth.from(LocalDate.parse(text)) }.getOrNull()
        ?: throw InvalidDataException(listOf(Problem("month.invalid", "#/month", "Miesiąc w formacie RRRR-MM, np. 2026-11 (jest: $text).")))

internal fun parseDate(text: String, pointer: String): LocalDate =
    try {
        LocalDate.parse(text)
    } catch (_: DateTimeParseException) {
        throw InvalidDataException(listOf(Problem("date.invalid", pointer, "Data w formacie RRRR-MM-DD (jest: $text).")))
    }
