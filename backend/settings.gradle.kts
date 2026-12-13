pluginManagement {
    // wersja pluginu z gradle.properties (delegat `by settings` jest przestarzały, usunięty w Gradle 10)
    val quarkusPluginVersion = providers.gradleProperty("quarkusPluginVersion").get()
    val quarkusPluginId = providers.gradleProperty("quarkusPluginId").get()
    repositories {
        mavenCentral()
        gradlePluginPortal()
        mavenLocal()
    }
    plugins {
        id(quarkusPluginId) version quarkusPluginVersion
    }
}
rootProject.name="backend"
