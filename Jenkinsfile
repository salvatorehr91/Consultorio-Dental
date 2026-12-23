// Pipeline de practica tipo Flujo: build de imagen + smoke + despliegue
// manual aprobado. El CI diario sigue siendo GitHub Actions -> GHCR.
pipeline {
    agent any
    options { timestamps(); disableConcurrentBuilds() }
    environment {
        IMAGEN = "servidor/consultorio-dental-api:jenkins-${BUILD_NUMBER}"
    }
    stages {
        stage('Checkout') {
            steps { checkout scm }
        }
        stage('Build imagen') {
            steps { sh 'docker build -t $IMAGEN .' }
        }
        stage('Smoke /Version') {
            steps {
                sh '''
                  docker rm -f api-smoke >/dev/null 2>&1 || true
                  docker run -d --name api-smoke -p 192.168.0.180:18081:8080 \
                    -e ASPNETCORE_ENVIRONMENT=Production \
                    -e HttpsRedirection__Enabled=false \
                    -e Jwt__Key=clave-smoke-solo-para-prueba-1234567890 \
                    $IMAGEN
                  for i in $(seq 1 30); do
                    if curl -fs http://192.168.0.180:18081/Version; then echo; break; fi
                    sleep 2
                  done
                  curl -fs http://192.168.0.180:18081/Version
                  docker rm -f api-smoke
                '''
            }
        }
        stage('Desplegar en servidor') {
            steps {
                input message: 'Desplegar esta imagen en el servidor?', ok: 'Desplegar'
                sh '''
                  cd /opt/servidor/compose/api
                  cp .env .env.bak-jenkins
                  if grep -q '^API_IMAGE=' .env; then
                    sed -i "s|^API_IMAGE=.*|API_IMAGE=$IMAGEN|" .env
                  else
                    echo "API_IMAGE=$IMAGEN" >> .env
                  fi
                  docker compose up -d api
                  sleep 5
                  curl -fs http://192.168.0.180:8081/Version
                '''
            }
        }
    }
    post {
        failure { sh 'docker rm -f api-smoke >/dev/null 2>&1 || true' }
    }
}
