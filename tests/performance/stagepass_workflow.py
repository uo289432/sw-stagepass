import random
import uuid

from locust import TaskSet, task
from locust.exception import StopUser


class StagePassWorkflow(TaskSet):
    def on_start(self):
        with self.client.post(
            "/api/auth/login",
            json={"email": "fan@stagepass.com", "password": "Password123!"},
            name="POST /api/auth/login",
            catch_response=True,
        ) as response:
            if response.status_code != 200:
                response.failure(f"Login failed with status {response.status_code}")
                raise StopUser()

            try:
                login_data = response.json()
            except ValueError:
                response.failure("Login returned invalid JSON")
                raise StopUser()

            token = login_data.get("access_token") if isinstance(login_data, dict) else None
            if not token:
                response.failure("Login response did not contain an access token")
                raise StopUser()

            response.success()

        self.auth_headers = {"Authorization": f"Bearer {token}"}

        with self.client.post(
            "/graphql",
            json={"query": "query { concerts { id } }"},
            name="GraphQL initialize concerts",
            catch_response=True,
        ) as response:
            if response.status_code != 200:
                response.failure(
                    f"Concert initialization failed with status {response.status_code}"
                )
                raise StopUser()

            try:
                payload = response.json()
            except ValueError:
                response.failure("Concert initialization returned invalid JSON")
                raise StopUser()

            data = payload.get("data") if isinstance(payload, dict) else None
            concerts = data.get("concerts") if isinstance(data, dict) else None
            if not isinstance(concerts, list):
                response.failure("Concert initialization returned no concert list")
                raise StopUser()

            self.concert_ids = [
                concert["id"]
                for concert in concerts
                if isinstance(concert, dict) and concert.get("id")
            ]
            if not self.concert_ids:
                response.failure("Concert initialization returned no valid concert IDs")
                raise StopUser()

            response.success()

    @task(5)
    def browse_concerts(self):
        self.client.post(
            "/graphql",
            json={
                "query": """
                    query {
                      concerts {
                        id
                        title
                        availableSeatsSummary
                        totalSeatsSummary
                      }
                    }
                """
            },
            name="GraphQL browse concerts",
        )

    @task(3)
    def view_concert_detail(self):
        concert_id = random.choice(self.concert_ids)
        self.client.post(
            "/graphql",
            json={
                "query": """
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
                            topAlbums {
                              title
                              releaseDate
                              coverUrl
                            }
                            topTracks {
                              title
                              durationSeconds
                              previewUrl
                            }
                          }
                        }
                        venue {
                          id
                          name
                          city
                        }
                      }
                    }
                """,
                "variables": {"id": concert_id},
            },
            name="GraphQL concert detail",
        )
        self.client.get(
            f"/api/inventory/concerts/{concert_id}",
            headers=self.auth_headers,
            name="GET concert inventory",
        )

    @task(1)
    def reserve_and_cancel_ticket(self):
        concert_id = random.choice(self.concert_ids)
        inventory_response = self.client.get(
            f"/api/inventory/concerts/{concert_id}",
            headers=self.auth_headers,
            name="GET inventory for reservation",
        )
        if inventory_response.status_code != 200:
            return

        zones = inventory_response.json().get("zones", [])
        available_zones = [
            zone
            for zone in zones
            if zone.get("availableSeats", 0) > 0 and zone.get("id")
        ]
        if not available_zones:
            return

        zone = random.choice(available_zones)
        reservation_id = None
        with self.client.post(
            "/api/reservations",
            json={"ticketZoneId": zone["id"], "quantity": 1},
            headers={
                **self.auth_headers,
                "Idempotency-Key": str(uuid.uuid4()),
            },
            name="POST reservation",
            catch_response=True,
        ) as response:
            if response.status_code == 201:
                try:
                    reservation = response.json()
                except ValueError:
                    response.failure("Reservation returned invalid JSON")
                else:
                    reservation_id = (
                        reservation.get("id")
                        if isinstance(reservation, dict)
                        else None
                    )
                    if reservation_id:
                        response.success()
                    else:
                        response.failure("Reservation response did not contain an ID")
            elif response.status_code == 409:
                response.success()
            else:
                response.failure(
                    f"Reservation failed with status {response.status_code}"
                )

        if reservation_id:
            self.client.delete(
                f"/api/reservations/{reservation_id}",
                headers=self.auth_headers,
                name="DELETE reservation",
            )
