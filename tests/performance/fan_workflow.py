import random
import uuid

from locust import task
from locust.exception import StopUser

from base_workflow import BaseStagePassWorkflow


class FanWorkflow(BaseStagePassWorkflow):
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
        self._init_concerts()

    @task(3)
    def browse_concerts(self):
        self._browse_concerts()

    @task(3)
    def view_concert_detail(self):
        self._view_concert_detail()

    @task(2)
    def view_my_reservations(self):
        self.client.get(
            "/api/reservations/mine",
            headers=self.auth_headers,
            name="GET my reservations",
        )

    @task(2)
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
            z for z in zones if z.get("availableSeats", 0) > 0 and z.get("id")
        ]
        if not available_zones:
            return

        zone = random.choice(available_zones)
        reservation_id = None
        with self.client.post(
            "/api/reservations",
            json={"ticketZoneId": zone["id"], "quantity": 1},
            headers={**self.auth_headers, "Idempotency-Key": str(uuid.uuid4())},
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
                        reservation.get("id") if isinstance(reservation, dict) else None
                    )
                    if reservation_id:
                        response.success()
                    else:
                        response.failure("Reservation response did not contain an ID")
            elif response.status_code == 409:
                response.success()
            else:
                response.failure(f"Reservation failed with status {response.status_code}")

        if reservation_id:
            with self.client.delete(
                f"/api/reservations/{reservation_id}",
                headers=self.auth_headers,
                name="DELETE reservation",
                catch_response=True,
            ) as response:
                if response.status_code in (200, 204, 409):
                    response.success()
                else:
                    response.failure(f"Cancel failed with status {response.status_code}")