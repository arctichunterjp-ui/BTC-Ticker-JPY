// NOTE: file:// local repo because this build machine filters Java network
// access; artifacts were pre-downloaded with curl. On a normal machine use
// google(), mavenCentral(), gradlePluginPortal() instead.
pluginManagement {
    repositories {
        maven { url = uri("file:///home/hatch/workspace/android-toolchain/local-maven/") }
    }
}
dependencyResolutionManagement {
    repositoriesMode.set(RepositoriesMode.FAIL_ON_PROJECT_REPOS)
    repositories {
        maven { url = uri("file:///home/hatch/workspace/android-toolchain/local-maven/") }
    }
}
rootProject.name = "BTCTickerJPY"
include(":app")
