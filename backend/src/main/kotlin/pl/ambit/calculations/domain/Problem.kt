package pl.ambit.calculations.domain

/** Jeden błąd: kod stabilny dla frontu, wskaźnik pola (JSON Pointer) albo null i opis dla człowieka. */
data class Problem(val code: String, val pointer: String?, val detail: String)

sealed class DomainException(val problems: List<Problem>) :
    RuntimeException(problems.joinToString("; ") { it.detail }) {
    init {
        require(problems.isNotEmpty()) { "DomainException needs at least one problem" }
    }
}

/** Złe dane wejściowe: wszystkie problemy naraz → 400. */
class InvalidDataException(problems: List<Problem>) : DomainException(problems)

/** Brak obiektu → 404. */
class NotFoundException(problem: Problem) : DomainException(listOf(problem))

/** Operacja niedozwolona w bieżącym stanie (np. zamknięty miesiąc) → 409. */
class ConflictException(problem: Problem) : DomainException(listOf(problem))

/** Brak konfiguracji potrzebnej do wyliczenia (kalendarz, stawka) → 422. Nie zamieniamy jej na zero. */
class MissingConfigurationException(problems: List<Problem>) : DomainException(problems)
