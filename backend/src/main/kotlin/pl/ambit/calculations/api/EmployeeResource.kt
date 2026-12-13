package pl.ambit.calculations.api

import jakarta.enterprise.context.ApplicationScoped
import jakarta.persistence.Column
import jakarta.persistence.Entity
import jakarta.persistence.EntityManager
import jakarta.persistence.Id
import jakarta.persistence.Table
import jakarta.ws.rs.GET
import jakarta.ws.rs.Path
import org.hibernate.annotations.Immutable
import org.hibernate.annotations.Nationalized

data class EmployeeItem(val id: Int, val fullName: String)

@Entity
@Immutable
@Table(schema = "hr", name = "employees_list")
class EmployeeListView(
    @Id @Column(name = "id") var id: Int,
    @Nationalized @Column(name = "full_name") var fullName: String,
)

/** Słownik pracowników do list wyboru. Handler i port pominięte, bo to sam odczyt słownika z widoku. */
@Path("/api/employees")
@ApplicationScoped
class EmployeeResource(private val em: EntityManager) {
    @GET
    fun list(): List<EmployeeItem> =
        em.createQuery("select e from EmployeeListView e order by e.fullName, e.id", EmployeeListView::class.java)
            .resultList
            .map { EmployeeItem(it.id, it.fullName) }
}
