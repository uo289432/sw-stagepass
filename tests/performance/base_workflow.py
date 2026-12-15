import random

from locust import TaskSet
from locust.exception import StopUser


class BaseStagePassWorkflow(TaskSet):
    auth_headers: dict[str, str] = {}

    def _init_concerts(self):
        with self.client.post(
            "/graphql",
            json={"query": "query { concerts { id } }"},
            name="GraphQL initialize concerts",
            catch_response=True,
        ) as response:
            if response.status_code != 200:
                response.failure(f"Concert initialization failed with status {response.status_code}")
                raise StopUser()

            try:
                payload = response.json()
            except ValueError:
                response.failure("Concert initialization returned invalid JSON")
                raise StopUser()

            if payload.get("errors"):
                response.failure(f"GraphQL errors: {payload['errors']}")
                raise StopUser()

            concerts = (payload.get("data") or {}).get("concerts")
            if not isinstance(concerts, list):
                response.failure("Concert initialization returned no concert list")
                raise StopUser()

            self.concert_ids = [
                c["id"] for c in concerts if isinstance(c, dict) and c.get("id")
            ]
            if not self.concert_ids:
                response.failure("Concert initialization returned no valid concert IDs")
                raise StopUser()

            response.success()

    def _post_graphql(self, query: str, name: str, variables: dict | None = None):
        body = {"query": query}
        if variables:
            body["variables"] = variables

        with self.client.post(
            "/graphql",
            json=body,
            name=name,
            catch_response=True,
        ) as response:
            if response.status_code != 200:
                response.failure(f"HTTP {response.status_code}")
                return

            try:
                payload = response.json()
            except ValueError:
                response.failure("Invalid JSON in GraphQL response")
                return

            if payload.get("errors"):
                response.failure(
                    f"GraphQL error: {payload['errors'][0].get('message', 'unknown')}"
                )
            elif payload.get("data") is None:
                response.failure("Empty GraphQL data")
            else:
                response.success()

    def _browse_concerts(self):
        self._post_graphql(
            """
            query {
              concerts {
                id
                title
                availableSeatsSummary
                totalSeatsSummary
              }
            }
            """,
            name="GraphQL browse concerts",
        )

    def _view_concert_detail(self):
        concert_id = random.choice(self.concert_ids)
        self._post_graphql(
            """
            query ConcertDetail($id: UUID!) {
              concertById(id: $id) {
                id
                title
                availableSeatsSummary
                totalSeatsSummary
                artist {
                  id
                  name
                  externalInfo {
                    deezerId
                    pictureUrl
                    fansCount
                    deezerUrl
                    source
                    topAlbums { title releaseDate coverUrl }
                    topTracks { title durationSeconds previewUrl }
                  }
                }
                venue { id name city }
              }
            }
            """,
            name="GraphQL concert detail",
            variables={"id": concert_id},
        )
        self.client.get(
            f"/api/inventory/concerts/{concert_id}",
            headers=self.auth_headers,
            name="GET concert inventory",
        )