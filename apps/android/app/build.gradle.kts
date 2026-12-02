plugins {
    alias(libs.plugins.android.application)
}

// URL de la API. Por defecto, el celular por USB con `adb reverse tcp:5080 tcp:5080`.
// En el emulador: ./gradlew assembleDebug -PboviumApiUrl=http://10.0.2.2:5080/
val apiUrl = (project.findProperty("boviumApiUrl") as String?) ?: "http://localhost:5080/"

android {
    namespace = "bo.bovium.app"
    compileSdk = 36

    defaultConfig {
        applicationId = "bo.bovium.app"
        minSdk = 29 // Android 10 o superior (RNF-08)
        targetSdk = 36
        versionCode = 1
        versionName = "0.1"
        buildConfigField("String", "API_URL", "\"$apiUrl\"")
    }

    buildFeatures {
        viewBinding = true
        buildConfig = true
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    testOptions {
        unitTests.isReturnDefaultValues = true
    }
}

dependencies {
    implementation(libs.appcompat)
    implementation(libs.material)
    implementation(libs.constraintlayout)
    implementation(libs.recyclerview)
    implementation(libs.swiperefresh)
    implementation(libs.core)
    implementation(libs.lifecycle.viewmodel)
    implementation(libs.lifecycle.livedata)
    implementation(libs.navigation.fragment)
    implementation(libs.navigation.ui)
    implementation(libs.retrofit)
    implementation(libs.retrofit.gson)
    implementation(libs.okhttp.logging)
    implementation(libs.room.runtime)
    annotationProcessor(libs.room.compiler)
    implementation(libs.work.runtime)

    testImplementation(libs.junit)
    testImplementation(libs.mockwebserver)
    testImplementation(libs.core.testing)
}
