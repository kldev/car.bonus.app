# syntax=docker/dockerfile:1
# Backend do showcase: build w kontenerze (JDK 25), jar z danymi demo i Swagger UI, uruchomienie na JRE 25.

FROM eclipse-temurin:25-jdk AS build
WORKDIR /src
# najpierw wrapper i skrypty Gradle: warstwa z dystrybucją Gradle zostaje w cache, póki się nie zmienią
COPY gradlew settings.gradle.kts build.gradle.kts gradle.properties ./
COPY gradle gradle
RUN --mount=type=cache,target=/root/.gradle ./gradlew --version --no-daemon -q
COPY src src
# lokalizacje Flyway i Swagger UI są ustalane przy budowaniu: showcase dostaje db/demo (dane z artykułu)
RUN --mount=type=cache,target=/root/.gradle ./gradlew build -x test --no-daemon --console=plain \
      -Dquarkus.flyway.locations=db/migration,db/demo \
      -Dquarkus.swagger-ui.always-include=true

FROM eclipse-temurin:25-jre
WORKDIR /app
COPY --from=build --chown=10001:10001 /src/build/quarkus-app/lib/ lib/
COPY --from=build --chown=10001:10001 /src/build/quarkus-app/*.jar ./
COPY --from=build --chown=10001:10001 /src/build/quarkus-app/app/ app/
COPY --from=build --chown=10001:10001 /src/build/quarkus-app/quarkus/ quarkus/
USER 10001:10001
EXPOSE 8080
ENV JAVA_OPTS="-XX:MaxRAMPercentage=75.0 -Dquarkus.http.host=0.0.0.0"
# readiness bez curla: zapytanie HTTP przez /dev/tcp basha
HEALTHCHECK --start-period=60s --start-interval=1s --interval=10s --timeout=3s --retries=3 \
  CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /q/health/ready HTTP/1.0\\r\\n\\r\\n' >&3 && head -1 <&3 | grep -q ' 200 '"]
ENTRYPOINT ["sh", "-c", "exec java $JAVA_OPTS -jar quarkus-run.jar"]
